var totalSeconds = 0;
function updateClock(){
    totalSeconds++;

    let minutes = Math.floor((totalSeconds % 3600) / 60);
    let seconds = Math.floor(totalSeconds % 60);
    minutes = minutes < 10 ? '0' + minutes : minutes;
    seconds = seconds < 10 ? '0' + seconds : seconds;

    clientElements.clockWaiting.textContent = `${minutes}:${seconds}`;
}

var zoomStart = 19.00;
var zoomEnd = 10.00;

function updateZoomMap() {
    if (zoomStart <= zoomEnd || !map || !addressUser) {
        clearInterval(zoomInterval);
        zoomInterval = null;
        return;
    }

    map.setLocation({
        center: [addressUser.lon, addressUser.lat],
        zoom: zoomStart,
        duration: 300
    });

    zoomStart -= 0.01;
}

function stopWaitingAnimation() {
    if (zoomInterval) {
        clearInterval(zoomInterval);
        zoomInterval = null;
    }
    if (secondsInterval) {
        clearInterval(secondsInterval);
        secondsInterval = null;
    }
    totalSeconds = 0;
    zoomStart = 19.00;
}
