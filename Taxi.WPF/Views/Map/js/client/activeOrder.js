function renderDriverComingCard(){
    const card = clientElements.driverComingScreen;
    if (!card || !SendClientAcceptOrder) return;

    const data = SendClientAcceptOrder;
    const find = selector => card.querySelector(selector);

    find('.timeToBe').textContent = `Через ~ приедет`;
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

function setRouteInfo(){
    clientElements.driverComingScreen.querySelector('.timeToBe').textContent = `Через ~${driverAddressRoute.durationMinutes} приедет`;
}

function clearOrderRouteAndMarkers() {
    if (!map) return;

    if (routeLine) {
        map.removeChild(routeLine);
        routeLine = null;
    }
    removeMarker(MarkerType.DESTINATION);
    removeMarker(MarkerType.DRIVER_TO_CLIENT);
    removeMarker(MarkerType.CLIENT_WAITING);
    lastBounds = null;
}

function focusClientAfterCancel() {
    if (!map || !addressUser) return;
    map.setLocation({
        center: [addressUser.lon, addressUser.lat],
        zoom: 16,
        duration: 800
    });
}

function removeRoute() {
    clearOrderRouteAndMarkers();
}

function resetTransientOrderData() {
    CurrentOrder = null;
    SendClientAcceptOrder = null;
    driverAddressRoute = null;
}

function updateORderState(nextState){
    if (nextState !== CLIENT_STATE.WAITING) stopWaitingAnimation();
    if (nextState === CLIENT_STATE.DRIVER_COMING){
        renderDriverComingCard();
        postToHost({type: 'getDriverRoute'});
    }
}
