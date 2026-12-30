const connection = document.getElementById("connection");
const tracks = document.getElementById("tracks");
const shown = new Set();

function show(track, pushed) {
    // The list and a push can both have a launch, so its id says whether it is on the page already.
    if (shown.has(track.launchId)) return;
    shown.add(track.launchId);
    document.getElementById("empty").hidden = true;

    const row = document.createElement("tr");
    row.classList.toggle("pushed", pushed);
    for (const text of [track.rocket, track.station, new Date(track.trackedAt).toLocaleTimeString(), track.launchId]) {
        row.insertCell().textContent = text;
    }
    tracks.prepend(row);
}

const events = new EventSource("/events/tracking");

events.addEventListener("rocket.tracked", message => {
    // The id is the one of the event, which finds its trace in the dashboard.
    console.info("rocket.tracked", message.lastEventId);
    show(JSON.parse(message.data), true);
});

// A client gets the events published while it is connected. So each time it connects, it reads what it missed.
events.addEventListener("open", async () => {
    connection.textContent = "Connected";
    const response = await fetch("/api/tracks");
    for (const track of (await response.json()).reverse()) show(track, false);
});

events.addEventListener("error", () => {
    connection.textContent = "Connecting again";
});
