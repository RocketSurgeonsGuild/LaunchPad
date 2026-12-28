#!/usr/bin/env bash
# Publishes Packages.Aot, which roots LaunchPad's packages, and fails on a trimming/AOT warning from LaunchPad or from a dependency
# Packages.Aot/dependency-warnings.txt doesn't list. Then publishes the AOT server, fails on any trimming/AOT warning, and runs a round trip
# against the native binary with curl, as any client generated from its OpenAPI document would, while other curls listen to its event hosts.
set -euo pipefail
cd "$(dirname "$0")"
rid="${RID:-$(dotnet --info | awk '/ RID:/ {print $2; exit}')}"
out="$(mktemp -d)"
base=http://127.0.0.1:5098
# (Not kill 0, the whole process group, when the server never started.)
trap '[[ -n "${events_pid:-}" ]] && kill "$events_pid" 2>/dev/null; [[ -n "${hub_pid:-}" ]] && kill "$hub_pid" 2>/dev/null; [[ -n "${server_pid:-}" ]] && kill "$server_pid" 2>/dev/null; rm -rf "$out"' EXIT

packages_log="$out/packages.log"
dotnet publish Packages.Aot -c Release -r "$rid" -o "$out/packages" > "$packages_log" 2>&1 || { cat "$packages_log"; exit 1; }
known="$(grep -vE '^\s*(#|$)' Packages.Aot/dependency-warnings.txt)"
unexpected=0
# IL2104/IL3053 name the assembly; every other warning starts with the type or member it is in (or the assembly, for IL2101).
assembly_warning="(IL2104|IL3053): Assembly '([^']+)'"
member_warning='warning IL[0-9]+: ([^ :(]+)'
while IFS= read -r line; do
    if [[ "$line" =~ $assembly_warning ]]; then origin="${BASH_REMATCH[2]}"
    elif [[ "$line" =~ $member_warning ]]; then origin="${BASH_REMATCH[1]}"
    else origin="$line"; fi
    listed=0
    while IFS= read -r prefix; do [[ "$origin" == "$prefix"* ]] && { listed=1; break; }; done <<< "$known"
    if [[ $listed == 0 ]]; then echo "::error::unexpected trimming/AOT warning: $line"; unexpected=1; fi
done < <(grep -E 'warning (IL[0-9]+|SYSLIB1[0-9]+)' "$packages_log" | sed -E 's/ \[[^]]*\]$//' | sort -u)
if [[ $unexpected == 1 ]]; then echo "::error::Packages.Aot published with warnings from LaunchPad, or from a dependency Packages.Aot/dependency-warnings.txt doesn't list"; exit 1; fi
echo "LaunchPad's packages publish with native AOT without warnings of their own ($rid)"

log="$out/publish.log"
dotnet publish Api.Aot.Server -c Release -r "$rid" -o "$out/server" > "$log" 2>&1 || { cat "$log"; exit 1; }
if grep -E 'warning (IL[0-9]+|SYSLIB1[0-9]+)|analysis warning IL' "$log"; then echo "::error::Api.Aot.Server published with trimming/AOT warnings"; exit 1; fi
"$out/server/Api.Aot.Server" --urls "$base" > "$out/server.log" 2>&1 &
server_pid=$!
for _ in $(seq 1 40); do curl -s -o /dev/null "$base/api/rockets" && break; sleep 0.25; done

fail() { echo "::error::$1"; cat "$out/server.log"; exit 1; }
# Prints the body, then the status code on the last line.
call() { curl -s -w '\n%{http_code}' -H 'Content-Type: application/json' "$@"; }
expect() { local response="$1" status="$2" text="${3:-}"; [[ "$(tail -n1 <<< "$response")" == "$status" ]] || fail "expected $status: $response"; [[ -z "$text" || "$response" == *"$text"* ]] || fail "expected '$text': $response"; }

# An event host sends its events to the clients that pass its policy, from the moment it has answered them.
expect "$(call "$base/events/rocket")" 401
expect "$(call -H 'X-Role: tourist' "$base/events/rocket")" 403
curl -sN -H 'X-Role: crew' "$base/events/rocket" > "$out/events.log" &
events_pid=$!
# Waits for a line of the event stream, for ten seconds at most.
heard() { for _ in $(seq 1 40); do grep -qxF -- "$1" "$out/events.log" && return; sleep 0.25; done; fail "expected '$1' in the event stream: $(cat "$out/events.log")"; }
heard ': connected'

# An event host over SignalR does the same by calling the client's methods. curl speaks enough of SignalR for that: it negotiates, reads what
# the server sends as server-sent events, and sends messages, each of which ends with a record separator, with a POST.
expect "$(call -X POST "$base/events/rocket-updates/negotiate?negotiateVersion=1")" 401
expect "$(call -X POST -H 'X-Role: tourist' "$base/events/rocket-updates/negotiate?negotiateVersion=1")" 403
negotiated="$(call -X POST -H 'X-Role: crew' "$base/events/rocket-updates/negotiate?negotiateVersion=1")"
expect "$negotiated" 200 '"connectionToken"'
hub="$base/events/rocket-updates?id=$(sed -n 's/.*"connectionToken":"\([^"]*\)".*/\1/p' <<< "$negotiated")"
curl -sN -H 'X-Role: crew' -H 'Accept: text/event-stream' "$hub" > "$out/hub.log" &
hub_pid=$!
# Waits for a message of the hub that matches a pattern, for ten seconds at most.
called() { for _ in $(seq 1 40); do grep -qE -- "$1" "$out/hub.log" && return; sleep 0.25; done; fail "expected '$1' from the hub: $(cat "$out/hub.log")"; }
# The connection takes a message once its event stream is open, which the comment SignalR starts it with says.
called '^:'
tell() { expect "$(printf '%s\036' "$1" | curl -s -w '\n%{http_code}' -H 'X-Role: crew' --data-binary @- "$hub")" 200; }
tell '{"protocol":"json","version":1}'
called '^data: \{\}'
# There is nothing to call on the server.
tell '{"type":1,"invocationId":"1","target":"OnConnectedAsync","arguments":[]}'
called '"type":3,"invocationId":"1","error":'

trace=0af7651916cd43dd8448eb211c80319c
created="$(call -X POST -H "traceparent: 00-$trace-b7ad6b7169203331-01" "$base/api/rockets" -d '{"name":"Falcon"}')"
expect "$created" 201 '"id"'
id="$(sed -n 's/.*"id":"\([0-9a-f-]*\)".*/\1/p' <<< "$created" | head -n1)"
expect "$(call "$base/api/rockets/$id")" 200 '"name":"Falcon"'
heard 'event: rocket.added'
heard "data: {\"id\":\"$id\",\"name\":\"Falcon\"}"
# The event and its CloudEvents attributes, with the trace of the request that published it.
called "\"target\":\"rocket.added\",\"arguments\":\[\{\"id\":\"$id\",\"name\":\"Falcon\"\},\{\"id\":\"[0-9a-f-]+\",\"type\":\"rocket.added\",\"time\":\"[^\"]+\",\"traceparent\":\"00-$trace-[0-9a-f]{16}-01\"\}\]"
expect "$(call -X PUT "$base/api/rockets/$id" -d '{"name":"Falcon 9"}')" 200 '"name":"Falcon 9"'
expect "$(call "$base/api/rockets?name=Falcon%209")" 200 "\"id\":\"$id\""
expect "$(call -X DELETE "$base/api/rockets/$id")" 204
heard 'event: RocketFate'
heard "data: {\"id\":\"$id\"}"
called "\"target\":\"RocketFate\",\"arguments\":\[\{\"id\":\"$id\"\},"
expect "$(call "$base/api/rockets/$id")" 404
if grep -q 'fail:' "$out/server.log"; then fail "server logged failures"; fi
echo "native AOT round trip, event stream and SignalR hub OK ($rid)"
