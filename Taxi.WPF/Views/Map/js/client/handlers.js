async function setPoint(who, which, lat, lon, address, isZoom = false) {
    await ymaps3.ready;

    if (which !== 'from' && which !== 'to') {
        console.warn('Неизвестная точка:', which);
        return;
    }

    if (which == 'from') {
        addressOtkuda = address;
        addressOtkudaCoord = { lat: lat, lon: lon };
        addressUser = { lat: addressOtkudaCoord.lat, lon: addressOtkudaCoord.lon };

        if (!IsSearchInput1)
            clientElements.searchInput.value = address;

        clientElements.placeholderSearch1.classList.add('active');


    } else {
        addressKuda = address;
        addressKudaCoordAddress = new Address(lat, lon, address);
        clientElements.searchInput2.value = address;
    }
    let markerType;
    console.info("\n\nwho = ", who, "\n\n");

    switch (clientState) {
        case CLIENT_STATE.ORDER:
            markerType = which === 'from' ? MarkerType.CLIENT_DEFAULT : MarkerType.DESTINATION;
            break;

        case CLIENT_STATE.WAITING:
            markerType = MarkerType.CLIENT_WAITING;
            break;

        case CLIENT_STATE.DRIVER_COMING:
            markerType = which === 'from' ? MarkerType.DRIVER_TO_CLIENT : MarkerType.CLIENT_WAITING;
            break;

        case CLIENT_STATE.DRIVER_ARRIVED:
            markerType = which === 'from' ? MarkerType.DRIVER_TO_CLIENT : MarkerType.CLIENT_WAITING;
            break;
        case CLIENT_STATE.IN_TRIP:
            markerType = which === 'from' ? MarkerType.DRIVER_TO_CLIENT : MarkerType.DESTINATION;
            break;
        default:
            break;
    }

    const shouldZoom = isZoom || (clientState === CLIENT_STATE.ORDER && which === 'from');
    await applyPoint(markerType, [lon, lat], shouldZoom);
};

async function setAddressOtkuda(which, lat, lon, address) {
    await ymaps3.ready;
    console.info("setAddressOtkuda");
    addressOtkuda = address;
    addressOtkudaCoord = { lat: lat, lon: lon };
    addressUser = { lat: lat, lon: lon };

    clientElements.searchInput.value = address;
    clientElements.placeholderSearch1.classList.add('active');


    const markerType = which === 'from' ? MarkerType.CLIENT_DEFAULT : MarkerType.DESTINATION;
    await applyPoint(markerType, [lon, lat], markerType === MarkerType.CLIENT_DEFAULT);
};

function SetAllTariff(tariffs, routeInfo) {
    tariffsList = [];
    tariffs.forEach(tar => {
        tariffsList.push(new Tariff(tar.tariffId, tar.className, tar.totalPrice, tar.displayTotalTime, tar.classPathVehicle, routeInfo?.distanceMeters !== -1))
    });
    selectTariff = tariffsList[0];
    UpdateTariff();
}

function SetDefaultSet(paymentMethodsLst, selectPaymentMethod) {
    selectedPaymentMethod = selectPaymentMethod;
    PaymentMethodList = []
    paymentMethodsLst.forEach(element => {
        PaymentMethodList.push(new PaymentMethod(element.id, element.name, element.paymentIconPath))
    });

    UpdateRBPaymentMethod();

}

function goToWaitingDriver(isCreated, orderId) {
    if (isCreated) {
        CurrentOrder = orderId;
        init_WaitingScreen();
        setClientState(CLIENT_STATE.WAITING);
    }
}



onHostMessage('SetDefaultSet', payload => {
    SetDefaultSet(payload.allPaymentsMethod, payload.selectPaymentMethod);
});

onHostMessage('setPoint', async payload => {
    await setPoint(payload.who, payload.which, payload.lat, payload.lon, payload.address);
    SetAllTariff(payload.tariffs, payload.routeInfo);
});

onHostMessage('setAddressOtkuda', async payload => {
    await setAddressOtkuda(payload.which, payload.lat, payload.lon, payload.address);
    SetAllTariff(payload.tariffs, payload.routeInfo);
});

onHostMessage('updateTariff', payload => {
    SetAllTariff(payload.tariffs, payload.routeInfo);

});

onHostMessage('showRoute', async payload => {
    // await showRoute(payload.coordinates, payload.startPoint, payload.endPoint);
    const routeInfo = RouteInfo.fromJSON(payload.routeInfo);
    clientTripRoute = routeInfo
    await showRoute(payload.coordinates);
    console.info(payload);
    SetAllTariff(payload.tariffs, payload.routeInfo);
     
});

onHostMessage('GoToWaitingDriver', payload => {
    // console.info(payload);
    goToWaitingDriver(payload.isCreated, payload.orderId);
});

onHostMessage('setClientState', payload => {
    const nextState = typeof payload === 'string' ? payload : payload?.state;
    setClientState(nextState);
});

onHostMessage('showRouteMain', async payload => {
    // if (clientState !== CLIENT_STATE.DRIVER_COMING) return;

    const route = RouteInfo.fromJSON(payload);
    if (!route  || route.coordinates.length < 2) return;

    driverAddressRoute = route;
    if (clientState === CLIENT_STATE.DRIVER_ARRIVED) return;
    await showRoute(route.coordinates);
    setRouteInfo();
});

onHostMessage('acceptOrder', async payload => {
    // console.info(payload);

    const addressDriver = Address.fromJSON(payload.addressDriver);
    SendClientAcceptOrder = { ...payload, addressDriver};
    CurrentOrder = payload.orderId;

    await applyPoint(MarkerType.DRIVER_TO_CLIENT, addressDriver.coords);
    setClientState(CLIENT_STATE.DRIVER_COMING);

});


onHostMessage('notifyCancelOrder', payload => {
    console.info('\n\n\n\n');
    console.info(payload);
    applyOrderCanceled(payload || {}, true);
});

onHostMessage('arrivedToClient', payload => {
    // applyOrderCanceled(payload || {});
    setClientState(CLIENT_STATE.DRIVER_ARRIVED);
});
onHostMessage('startTrip', payload => {
    // applyOrderCanceled(payload || {});

    setClientState(CLIENT_STATE.IN_TRIP);
});
onHostMessage('competeTrip', payload => {
    // applyOrderCanceled(payload || {});

    setClientState(CLIENT_STATE.ARRIVED);
});
