
function cacheClientElements() {
    clientElements.layer = document.getElementById('ui-layer');
    clientElements.orderScreen = document.getElementById('order-screen');
    clientElements.waitingScreen = document.getElementById('waiting-screen');
    clientElements.driverComingScreen = document.getElementById('driver-coming-screen');
    clientElements.inTripScreen = document.getElementById('in-trip-screen');
    clientElements.arrivedScreen = document.getElementById('arrived-screen');
    clientElements.canceledScreen = document.getElementById('canceled-screen');

    clientElements.searchInput = document.getElementById('search');
    clientElements.searchInput2 = document.getElementById('search2');
    clientElements.suggestList1 = document.getElementById('suggest-list1');
    clientElements.suggestList2 = document.getElementById('suggest-list2');
    clientElements.placeholderSearch1 = document.getElementById('placeholderSearch1');
    clientElements.placeholderSearch2 = document.getElementById('placeholderSearch2');

    clientElements.waitingSearchInput1 = document.getElementById('search1Waiting');
    clientElements.waitingSearchInput2 = document.getElementById('search2Waiting');
    clientElements.clockWaiting = document.getElementById('clockWaiting');
    clientElements.waitingPaymentMethod = document.querySelector('.waiting-paymentMethod');

    clientElements.btnPaymentMethod = document.querySelector('.btnPaymentMethod');
    clientElements.btnConfirm = document.getElementById('btn-confirm');
    clientElements.btnConfirmCancelOrder = document.getElementById('btn-confirm-cancelOrder');
    clientElements.methodPayment = document.getElementById('methodPayment');
    clientElements.modal = document.querySelector('.Modal');
    clientElements.modalClose = document.querySelector('.modal-close');
    clientElements.paymentList = document.querySelector('.payment-list');
    clientElements.snackbar = document.getElementById('snackbar');
    clientElements.modalWait = document.querySelector('.ModalWait');
    clientElements.tariffWrapper = document.querySelector('.tariffWrapper');

    order_screen = clientElements.orderScreen;
    waiting_screen = clientElements.waitingScreen;
    driver_coming_screen = clientElements.driverComingScreen;
    in_trip_screen = clientElements.inTripScreen;
    arrived_screen = clientElements.arrivedScreen;
    canceled_screen = clientElements.canceledScreen;

    input_seach1 = clientElements.searchInput;
    input_seach2 = clientElements.searchInput2;
    suggestList1 = clientElements.suggestList1;
    suggestList2 = clientElements.suggestList2;
    placeholderSearch1 = clientElements.placeholderSearch1;
    placeholderSearch2 = clientElements.placeholderSearch2;
    modelWindow = clientElements.modal;
    outputFieldPayMethod = clientElements.methodPayment;
}

function setClientState(nextState) {
    clientState = nextState;
    clientElements.layer.dataset.state = nextState;
    updateORderState(nextState);
}

async function initClient() {
    cacheClientElements();
    setClientState(CLIENT_STATE.ORDER);

    await initMap();

    init_OrderScreen();

    // let a1 = Address.fromJSON({
    //   "lat": 55.943215,
    //   "lon": 37.318936,
    //   "address": "Овражная улица, 24к8"
    // });
    // let us = Address.fromJSON({
    //   "lat": 55.947873,
    //   "lon": 37.297934,
    //   "address": "улица Чапаева, 5"
    // });
    // console.info(us.address);
    // console.info(a1.address);
    // await applyPoint(MarkerType.DRIVER_TO_CLIENT, us.coords);
    // await applyPoint(MarkerType.DESTINATION, a1.coords);
    // let rou = RouteInfo.fromJSON( {
    //   "distanceMeters": 2166.388,
    //   "durationSeconds": 431.728,
    //   "coordinates": [
    //     [ 55.947805, 37.298199 ],
    //     [ 55.94784, 37.298227 ],
    //     [ 55.947618, 37.299197 ],
    //     [ 55.947449, 37.299939 ],
    //     [ 55.947678, 37.300111 ],
    //     [ 55.947586, 37.300525 ],
    //     [ 55.94725, 37.300348 ],
    //     [ 55.947168, 37.300305 ],
    //     [ 55.947003, 37.300251 ],
    //     [ 55.946949, 37.300233 ],
    //     [ 55.946859, 37.300203 ],
    //     [ 55.946736, 37.300173 ],
    //     [ 55.946643, 37.30015 ],
    //     [ 55.945995, 37.299988 ],
    //     [ 55.945252, 37.299802 ],
    //     [ 55.945211, 37.299792 ],
    //     [ 55.945165, 37.299783 ],
    //     [ 55.945094, 37.299768 ],
    //     [ 55.944808, 37.299708 ],
    //     [ 55.944429, 37.299629 ],
    //     [ 55.944068, 37.29954 ],
    //     [ 55.943832, 37.299478 ],
    //     [ 55.943761, 37.300184 ],
    //     [ 55.943753, 37.300265 ],
    //     [ 55.943726, 37.300536 ],
    //     [ 55.94367, 37.301063 ],
    //     [ 55.943552, 37.302192 ],
    //     [ 55.943394, 37.303608 ],
    //     [ 55.943305, 37.304298 ],
    //     [ 55.943259, 37.30457 ],
    //     [ 55.943237, 37.304678 ],
    //     [ 55.9432, 37.304985 ],
    //     [ 55.943051, 37.306422 ],
    //     [ 55.942927, 37.307462 ],
    //     [ 55.942898, 37.307528 ],
    //     [ 55.94258, 37.308242 ],
    //     [ 55.942402, 37.309041 ],
    //     [ 55.942623, 37.309326 ],
    //     [ 55.943173, 37.309888 ],
    //     [ 55.94389, 37.310596 ],
    //     [ 55.944235, 37.310938 ],
    //     [ 55.944947, 37.311609 ],
    //     [ 55.945517, 37.312142 ],
    //     [ 55.945715, 37.312328 ],
    //     [ 55.944872, 37.315037 ],
    //     [ 55.944483, 37.316286 ],
    //     [ 55.94442, 37.316492 ],
    //     [ 55.944196, 37.317227 ],
    //     [ 55.944117, 37.317487 ],
    //     [ 55.943932, 37.3181 ],
    //     [ 55.943685, 37.318962 ],
    //     [ 55.943637, 37.318938 ],
    //     [ 55.943246, 37.31874 ]
    //   ]
    // });
    // console.info(rou);
    // await showRoute(rou.coordinates, {fitBounds: true})
    // console.info(addressUser);
    // await applyPoint(MarkerType.DRIVER_TO_CLIENT, [ 37.31929192527213, 55.94347902069923], true);
    // const from = turf.point([37.6173, 55.7558]);
    // const to = turf.point([37.5379, 55.7495]);
    // const distance = turf.distance(from, to, { units: 'km' });
    // console.log(distance)
}

initClient();
