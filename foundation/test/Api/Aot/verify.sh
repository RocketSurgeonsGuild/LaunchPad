#!/usr/bin/env bash
# Publishes Packages.Aot, which roots LaunchPad's packages, and fails on a trimming/AOT warning from LaunchPad or from a dependency
# Packages.Aot/dependency-warnings.txt doesn't list. Then publishes Authorization.Aot, a console application with access rules, without any
# such warning, and runs it: it fails unless each request is answered as its rules say. Then publishes the AOT server, fails on any trimming/AOT warning, and runs a round trip
# against the native binary with curl, as any client generated from its OpenAPI document would, while other curls listen to its event hosts
# and a process that speaks as much AMQP as an Azure Service Bus namespace (Events.AzureServiceBus.Tests.Broker) takes what it sends to a topic,
# and delivers it to the server's own subscription.
# Last, builds the application, whose joints wire it, checks the OpenAPI and AsyncAPI files its build writes, and asks its JIT binary and its
# native one for each document: both answer, and alike.
set -euo pipefail
cd "$(dirname "$0")"
rid="${RID:-$(dotnet --info | awk '/ RID:/ {print $2; exit}')}"
out="$(mktemp -d)"
base=http://127.0.0.1:5098
# (Not kill 0, the whole process group, when the server never started.)
trap '[[ -n "${limited_pid:-}" ]] && kill "$limited_pid" 2>/dev/null; [[ -n "${limited_hub_pid:-}" ]] && kill "$limited_hub_pid" 2>/dev/null; [[ -n "${hub_pid:-}" ]] && kill "$hub_pid" 2>/dev/null; [[ -n "${broker_pid:-}" ]] && kill "$broker_pid" 2>/dev/null; [[ -n "${events_pid:-}" ]] && kill "$events_pid" 2>/dev/null; [[ -n "${server_pid:-}" ]] && kill "$server_pid" 2>/dev/null; rm -rf "$out"' EXIT

known="$(grep -vE '^\s*(#|$)' Packages.Aot/dependency-warnings.txt)"
# IL2104/IL3053 name the assembly; every other warning starts with the type or member it is in (or the assembly, for IL2101).
assembly_warning="(IL2104|IL3053): Assembly '([^']+)'"
member_warning='warning IL[0-9]+: ([^ :(]+)'
# Fails on a trimming/AOT warning in the log of a publish whose origin dependency-warnings.txt doesn't list.
only_known_warnings() {
    local project="$1" publish_log="$2" unexpected=0 line origin listed prefix
    while IFS= read -r line; do
        if [[ "$line" =~ $assembly_warning ]]; then origin="${BASH_REMATCH[2]}"
        elif [[ "$line" =~ $member_warning ]]; then origin="${BASH_REMATCH[1]}"
        else origin="$line"; fi
        listed=0
        while IFS= read -r prefix; do [[ "$origin" == "$prefix"* ]] && { listed=1; break; }; done <<< "$known"
        if [[ $listed == 0 ]]; then echo "::error::unexpected trimming/AOT warning: $line"; unexpected=1; fi
    done < <(grep -E 'warning (IL[0-9]+|SYSLIB1[0-9]+)' "$publish_log" | sed -E 's/ \[[^]]*\]$//' | sort -u)
    if [[ $unexpected == 1 ]]; then echo "::error::$project published with warnings from LaunchPad, or from a dependency Packages.Aot/dependency-warnings.txt doesn't list"; exit 1; fi
}

packages_log="$out/packages.log"
dotnet publish Packages.Aot -c Release -r "$rid" -o "$out/packages" > "$packages_log" 2>&1 || { cat "$packages_log"; exit 1; }
only_known_warnings Packages.Aot "$packages_log"
echo "LaunchPad's packages publish with native AOT without warnings of their own ($rid)"

log="$out/authorization.log"
dotnet publish Authorization.Aot -c Release -r "$rid" -o "$out/authorization" > "$log" 2>&1 || { cat "$log"; exit 1; }
if grep -E 'warning (IL[0-9]+|SYSLIB1[0-9]+)|analysis warning IL' "$log"; then echo "::error::Authorization.Aot published with trimming/AOT warnings"; exit 1; fi
"$out/authorization/Authorization.Aot" > "$log" 2>&1 || { echo "::error::access rules don't hold under native AOT"; cat "$log"; exit 1; }
grep -q '^ok: a caller without the scope: Forbidden$' "$log" || { echo "::error::Authorization.Aot checked nothing"; cat "$log"; exit 1; }
echo "access rules hold under native AOT ($rid)"

log="$out/publish.log"
dotnet publish Api.Aot.Server -c Release -r "$rid" -o "$out/server" > "$log" 2>&1 || { cat "$log"; exit 1; }
if grep -E 'warning (IL[0-9]+|SYSLIB1[0-9]+)|analysis warning IL' "$log"; then echo "::error::Api.Aot.Server published with trimming/AOT warnings"; exit 1; fi
broker_log="$out/broker.log"
# in another area, so found by its name
broker="$(git ls-files --full-name ':(top,glob)**/Events.AzureServiceBus.Tests.Broker.csproj')"
[[ -n "$broker" ]] || { echo "::error::no project is named Events.AzureServiceBus.Tests.Broker"; exit 1; }
broker="$(git rev-parse --show-toplevel)/$broker"
dotnet build "$broker" -c Release -o "$out/broker" > "$broker_log" 2>&1 || { cat "$broker_log"; exit 1; }
dotnet "$out/broker/Events.AzureServiceBus.Tests.Broker.dll" > "$broker_log" 2>&1 &
broker_pid=$!
# Its first two lines are where it listens.
for _ in $(seq 1 40); do [[ "$(wc -l < "$broker_log")" -ge 2 ]] && break; sleep 0.25; done
export ServiceBus__ConnectionString="$(sed -n 1p "$broker_log")" ServiceBus__AdministrationConnectionString="$(sed -n 2p "$broker_log")"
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

# A stream ends when the sign-in of its client does, which curl sees as the end of the answer.
ends() { curl -sN --max-time 20 -H 'X-Role: crew' -H 'X-Expires-In: 2' "$@" || fail "expected the stream to end with the sign-in of its client: $*"; }
ends "$base/events/rocket" > "$out/expired.log"
grep -qxF ': connected' "$out/expired.log" || fail "expected a stream until the sign-in expired"
expect "$(call -H 'X-Role: crew' -H 'X-Expires-In: -1' "$base/events/rocket")" 401
negotiate() { call -X POST -H 'X-Role: crew' "$@" "$base/events/rocket-updates/negotiate?negotiateVersion=1"; }
token() { sed -n 's/.*"connectionToken":"\([^"]*\)".*/\1/p' <<< "$1"; }
ends -H 'Accept: text/event-stream' "$base/events/rocket-updates?id=$(token "$(negotiate -H 'X-Expires-In: 2')")" > "$out/expired-hub.log"
expect "$(negotiate -H 'X-Expires-In: -1')" 401
# One stream for each user is what this server allows.
curl -sN -H 'X-Role: crew' -H 'X-User: ada' "$base/events/rocket" > "$out/limited.log" &
limited_pid=$!
curl -sN -H 'X-Role: crew' -H 'X-User: ada' -H 'Accept: text/event-stream' "$base/events/rocket-updates?id=$(token "$(negotiate -H 'X-User: ada')")" > "$out/limited-hub.log" &
limited_hub_pid=$!
for _ in $(seq 1 40); do [[ -s "$out/limited.log" && -s "$out/limited-hub.log" ]] && break; sleep 0.25; done
expect "$(call -H 'X-Role: crew' -H 'X-User: ada' "$base/events/rocket")" 429 '"status":429'
expect "$(negotiate -H 'X-User: ada')" 429 '"status":429'
kill "$limited_pid" "$limited_hub_pid"; wait "$limited_pid" "$limited_hub_pid" 2>/dev/null || true
limited_pid=""; limited_hub_pid=""

trace=0af7651916cd43dd8448eb211c80319c
created="$(call -X POST -H "traceparent: 00-$trace-b7ad6b7169203331-01" "$base/api/rockets" -d '{"name":"Falcon"}')"
expect "$created" 201 '"id"'
id="$(sed -n 's/.*"id":"\([0-9a-f-]*\)".*/\1/p' <<< "$created" | head -n1)"
expect "$(call "$base/api/rockets/$id")" 200 '"name":"Falcon"'
heard 'event: rocket.added'
heard "data: {\"id\":\"$id\",\"name\":\"Falcon\"}"
# The request answers once the event is at its topic: this server has no outbox.
grep -qxF "rocket.added application/json rocket.added {\"id\":\"$id\",\"name\":\"Falcon\"}" "$broker_log" || fail "expected the event at its topic: $(cat "$broker_log")"
# Waits until a file has a line, for ten seconds at most.
logged() { for _ in $(seq 1 40); do grep -qxF -- "$2" "$1" && return; sleep 0.25; done; fail "expected '$2': $(cat "$1")"; }
# The server receives it too, and its handler runs in the trace of the request.
logged "$broker_log" "rocket.added/Subscriptions/workshop completed 1"
logged "$out/server.log" "Building Falcon in $trace"
# The event and its CloudEvents attributes, with the trace of the request that published it.
called "\"target\":\"rocket.added\",\"arguments\":\[\{\"id\":\"$id\",\"name\":\"Falcon\"\},\{\"id\":\"[0-9a-f-]+\",\"type\":\"rocket.added\",\"time\":\"[^\"]+\",\"traceparent\":\"00-$trace-[0-9a-f]{16}-01\"\}\]"
expect "$(call -X PUT "$base/api/rockets/$id" -d '{"name":"Falcon 9"}')" 200 '"name":"Falcon 9"'
expect "$(call "$base/api/rockets?name=Falcon%209")" 200 "\"id\":\"$id\""
expect "$(call -X DELETE "$base/api/rockets/$id")" 204
heard 'event: RocketFate'
heard "data: {\"id\":\"$id\"}"
called "\"target\":\"RocketFate\",\"arguments\":\[\{\"id\":\"$id\"\},"
expect "$(call "$base/api/rockets/$id")" 404
# A handler that runs when the server is told to stop finishes, and its message is settled.
expect "$(call -X POST "$base/api/rockets" -d '{"name":"Slow"}')" 201
for _ in $(seq 1 40); do grep -q '^Building Slow' "$out/server.log" && break; sleep 0.25; done
kill "$events_pid" "$hub_pid" "$server_pid" 2>/dev/null || true; wait "$server_pid" 2>/dev/null || true
finished() { grep -cxF "rocket.added/Subscriptions/workshop completed 1" "$broker_log"; }
# The broker says so before it answers the server, which is gone by now.
[[ "$(finished)" == 2 ]] || fail "expected the server to finish what it handled: $(cat "$broker_log")"
if grep -q 'fail:' "$out/server.log"; then fail "server logged failures"; fi
echo "native AOT round trip, event stream, SignalR hub, topic and subscription OK ($rid)"
wait "$events_pid" "$hub_pid" "$server_pid" 2>/dev/null || true
events_pid=""; hub_pid=""; server_pid=""

# The build writes the files only when its own output changed, which it reads from this cache.
rm -f Api.Aot.Application/obj/*.OpenApiFiles.cache
log="$out/build.log"
dotnet build Api.Aot.Application -c Release "-p:OpenApiDocumentsDirectory=$out/documents" > "$log" 2>&1 || { cat "$log"; exit 1; }
# An AsyncAPI document gets the prefix where an OpenAPI one has its name.
for file in :openapi _internal:openapi _asyncapi-internal:asyncapi _public-v2:asyncapi; do
    path="$out/documents/Api.Aot.Application${file%%:*}.json"
    grep -q "\"${file##*:}\": \"3\." "$path" || { echo "::error::the build didn't write the ${file##*:} document $path"; find "$out/documents"; cat "$log"; exit 1; }
done
log="$out/application.log"
dotnet publish Api.Aot.Application -c Release -r "$rid" -o "$out/application" > "$log" 2>&1 || { cat "$log"; exit 1; }
only_known_warnings Api.Aot.Application "$log"

documents="openapi/v1 openapi/internal asyncapi/internal asyncapi/public-v2"
# Starts the application and keeps each document it answers with, and the page of the viewer.
collect() {
    local name="$1"; shift
    "$@" --urls "$base" > "$out/server.log" 2>&1 &
    server_pid=$!
    for _ in $(seq 1 40); do curl -s -o /dev/null "$base/openapi/v1.json" && break; sleep 0.25; done
    for document in $documents; do
        [[ "$(curl -s -o "$out/$name-${document//\//-}.json" -w '%{http_code}' "$base/$document.json")" == 200 ]] || fail "expected the $name application to answer /$document.json"
    done
    curl -s "$base/scalar/" > "$out/$name-scalar.html"
    grep -q 'internal events' "$out/$name-scalar.html" || fail "expected the viewer of the $name application to list the AsyncAPI documents"
    # The parameters take what the document lists for them.
    expect "$(call -H 'others: Round,Square' "$base/patches/Round?backing=Square&stitches=7&rockets=0f8fad5b-d9cb-469f-a165-70867728950e")" 200 'Round Square 7 1 Round+Square Square'
    # A rejected request has one form, whether its response has a case for the failures or they are thrown.
    for patch in sew burn; do
        expect "$(call -X POST "$base/api/patches/$patch" -d '{"name":"x"}')" 422 '"errors":{"Name":[{"code":"MinLength","message":"Name must be at least 3 characters long","arguments":{"Name":"Name","Min":"3"}}]}'
    done
    if grep -q 'fail:' "$out/server.log"; then fail "the $name application logged failures"; fi
    kill "$server_pid"; wait "$server_pid" 2>/dev/null || true
    server_pid=""
}
collect jit dotnet "$(dotnet msbuild Api.Aot.Application -p:Configuration=Release -getProperty:TargetPath)"
collect native "$out/application/Api.Aot.Application"
for document in $documents; do
    diff "$out/jit-${document//\//-}.json" "$out/native-${document//\//-}.json" || { echo "::error::/$document.json differs between JIT (<) and native AOT (>)"; exit 1; }
done
grep -q '"/tenants/{tenant}/events/tenant"' "$out/native-asyncapi-public-v2.json" || fail "expected the event host in its AsyncAPI document"
for type in rocketRetired rocketLost reviewer reviewerRole; do
    grep -q "\"\$ref\": \"#/components/schemas/$type\"" "$out/native-asyncapi-internal.json" || fail "expected $type to have a schema of its own"
done
grep -q '"description": "Who signs it off."' "$out/native-asyncapi-internal.json" || fail "expected a member's own description beside the reference to its type"
grep -q '"/events/rocket-updates"' "$out/native-asyncapi-internal.json" && grep -q '"method": "rocket.added"' "$out/native-asyncapi-internal.json" || fail "expected the SignalR event host in its AsyncAPI document"
if grep -q 'messagepack' "$out/native-asyncapi-internal.json"; then fail "expected no MessagePack in an application that doesn't add it"; fi
if grep -q '/events/' "$out"/native-openapi-*.json; then fail "expected no event host in the OpenAPI documents"; fi
grep -q '"multipart/form-data"' "$out/native-openapi-v1.json" && grep -q '"image/png"' "$out/native-openapi-v1.json" && grep -q '"format": "binary"' "$out/native-openapi-v1.json" || fail "expected the upload and the file in the OpenAPI document"
grep -q '"Round",' "$out/native-openapi-v1.json" && grep -q '"default": "Square"' "$out/native-openapi-v1.json" && grep -q '"format": "uint16"' "$out/native-openapi-v1.json" || fail "expected the parameters no JSON context declares in the OpenAPI document"
echo "OpenAPI and AsyncAPI documents OK: written by the build, and the same under JIT and native AOT ($rid)"
