function renderDriverComingCard() {
    const card = clientElements.driverComingScreen;
    if (!card || !SendClientAcceptOrder) return;

    const data = SendClientAcceptOrder;
    const find = selector => card.querySelector(selector);

    find('.timeToBe').textContent = clientState === CLIENT_STATE.DRIVER_ARRIVED ? 'Водитель ждёт вас' : 'Через ~ приедет';
    find('.vehicleInfo').textContent = `${data.vehicleColor} ${data.vehicleModel}` ?? '';
    find('.vehicleNumber').textContent = data.vehicleNumber ?? '';
    find('.vehicleClassImg img').src = selectTariff.imgPath;
    const driverName = data.driverName ?? '';
    find('.driver-avatar').textContent = driverName[0]?.toUpperCase() ?? '';
    find('.driver-name').textContent = driverName;
    find('.driver-rating').textContent = data.ratingDriver != null
        ? Number(data.ratingDriver).toFixed(2).replace('.', ',')
        : '';
    find('.totalPoezdki').textContent = ` · ${data.driverPoezdok ?? 0} поездок`;

    find('.offer-price').textContent = `${Math.trunc(selectTariff.price)} ₽`;
    find('#search1Waiting').value = addressOtkuda ?? '';
    find('#search2Waiting').value = addressKuda ?? '';

    const paymentMethod = PaymentMethodList.find(p => p.id == selectedPaymentMethod);
    find('.coming-paymentMethod').innerHTML = paymentMethod
        ? `<div class="payment-info">
            <img src="${paymentMethod.pathIcon}" alt="${paymentMethod.name}" class="payment-icon">
            <span class="payment-name">${paymentMethod.name}</span>
        </div>`
        : '';
}

function renderInTripCard() {
    if (!in_trip_screen || !SendClientAcceptOrder) return;

    const data = SendClientAcceptOrder;
    const find = selector => in_trip_screen.querySelector(selector);

    find('.timeToBe').textContent = `Осталось ехать ~${driverAddressRoute.durationDisplay}`;
    find('.vehicleInfo').textContent = `${data.vehicleColor} ${data.vehicleModel}` ?? '';
    find('.vehicleNumber').textContent = data.vehicleNumber ?? '';
    find('.vehicleClassImg img').src = selectTariff.imgPath;
    const driverName = data.driverName ?? '';
    find('.driver-avatar').textContent = driverName[0]?.toUpperCase() ?? '';
    find('.driver-name').textContent = driverName;
    find('.driver-rating').textContent = data.ratingDriver != null
        ? Number(data.ratingDriver).toFixed(2).replace('.', ',')
        : '';
    find('.totalPoezdki').textContent = ` · ${data.driverPoezdok ?? 0} поездок`;

    find('.offer-price').textContent = `${Math.trunc(selectTariff.price)} ₽`;
    find('#search1Waiting').value = addressOtkuda ?? '';
    find('#search2Waiting').value = addressKuda ?? '';

    const paymentMethod = PaymentMethodList.find(p => p.id == selectedPaymentMethod);
    find('.coming-paymentMethod').innerHTML = paymentMethod
        ? `<div class="payment-info">
            <img src="${paymentMethod.pathIcon}" alt="${paymentMethod.name}" class="payment-icon">
            <span class="payment-name">${paymentMethod.name}</span>
        </div>`
        : '';
}
function setRouteInfo() {
    if (clientState !== CLIENT_STATE.DRIVER_COMING || !driverAddressRoute) return;
    clientElements.driverComingScreen.querySelector('.timeToBe').textContent = `Через ~${driverAddressRoute.durationDisplay} приедет`;
}

function clearOrderRouteAndMarkers(isCancel = false) {
    if (!map) return;

    if (routeLine) {
        map.removeChild(routeLine);
        routeLine = null;
    }
    for (const value of Object.values(MarkerType)) {
        if (isCancel && value === "clientDefault") continue;
        removeMarker(value);
    };
    // removeMarker(MarkerType.DESTINATION);
    // removeMarker(MarkerType.DRIVER_TO_CLIENT);
    // removeMarker(MarkerType.CLIENT_WAITING);
    // removeMarker(MarkerType.DRIVER);
    // removeMarker(MarkerType.DRIVER);
    lastBounds = null;
}

function getDriverArrivedCoords() {
    const marker = addressOtkudaCoord || addressUser;
    if (marker) {
        return [marker.lon, marker.lat];
    }
    const orderMarker = SendClientAcceptOrder?.orderRequest?.addressOtkuda;
    if (orderMarker && Number.isFinite(orderMarker.lat) && Number.isFinite(orderMarker.lon)) {
        return [orderMarker.lon, orderMarker.lat];
    }
    return null;
}

async function focusDriverArrivedOnMap() {
    if (!map) return;
    removeMarker(MarkerType.CLIENT_DEFAULT);

    clearOrderRouteAndMarkers();

    let coords = getDriverArrivedCoords();
    if (!coords) return;

    await applyPoint(MarkerType.CLIENT_DEFAULT, coords, true);
    coords = SendClientAcceptOrder.addressDriver.coords;
    await applyPoint(MarkerType.DRIVER_TO_CLIENT, coords);
}

function focusClientAfterCancel() {
    console.info("\n\n\n\n")
    console.info(addressUser);
    if (!map || !addressUser) return;
    map.setLocation({
        center: [addressUser.lon, addressUser.lat],
        zoom: 16,
        duration: 800
    });
}

async function showOnlyClientMarkerOnMap(isCancel = false) {
    if (!map) return;
    clearOrderRouteAndMarkers();

    const coords = isCancel ? [addressUser.lon, addressUser.lat] : addressKudaCoordAddress.coords;
    if (!coords) return;
    await applyPoint(MarkerType.CLIENT_DEFAULT, coords, true);
}


async function drawClientRoute(stage) {
    if (!map || stage !== CLIENT_STATE.IN_TRIP || !SendClientAcceptOrder?.addressDriver) return;

    clearOrderRouteAndMarkers();

    const destinationCoords = addressKudaCoordAddress.coords;
    if (!destinationCoords) return;

    await applyPoint(MarkerType.DRIVER, SendClientAcceptOrder.addressDriver.coords);
    await applyPoint(MarkerType.DESTINATION, destinationCoords);

    await showRoute(driverAddressRoute.coordinates);

}


function resetTransientOrderData() {
    CurrentOrder = null;
    SendClientAcceptOrder = null;
    driverAddressRoute = null;
}

function updateORderState(nextState) {
    if (nextState !== CLIENT_STATE.WAITING) stopWaitingAnimation();
    if (nextState === CLIENT_STATE.DRIVER_COMING) {
        renderDriverComingCard();
        postToHost({ type: 'getDriverRoute' });
    }
    else if (nextState === CLIENT_STATE.DRIVER_ARRIVED) {
        renderDriverComingCard();
        focusDriverArrivedOnMap();
    }
    else if (nextState === CLIENT_STATE.IN_TRIP) {
        renderInTripCard();
        drawClientRoute(nextState);
    }
    else if ( nextState === CLIENT_STATE.ORDER){
        
        // showOnlyClientMarkerOnMap(true);

    }

    else if (nextState === CLIENT_STATE.ARRIVED) {
        // syncClientLocationToArrivalPoint();
        showOnlyClientMarkerOnMap();
    }
}
