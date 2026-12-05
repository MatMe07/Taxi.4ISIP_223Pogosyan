let routeRenderToken = 0;

function removeDriverRoute() {
    if (!map) return;

    if (routeLine) {
        map.removeChild(routeLine);
        routeLine = null;
    }
    removeMarker(MarkerType.DESTINATION);
    removeMarker(MarkerType.CLIENT_WAITING);
    map.setLocation({
        center: [driverAddress.lon, driverAddress.lat],
        zoom: 16,
        duration: 800
    });
}

function clearDriverRoute() {
    routeRenderToken++;
    removeDriverRoute();
}

async function drawDriverRoute(stage) {
    if (!map) return;

    const isTrip = stage === 'in-trip';
    let from = null
    let to = null
    let coordinates = null
    if (isTrip) {
        from = order.request.addressOtkuda;
        to = order.request.addressKuda;
        coordinates = order.request.routeInfo.coordinates;
    }
    else {
        from = driverAddress;
        to = toClientRoute.addressKuda;
        coordinates = toClientRoute.coordinates;
    }
    // from = isTrip ? DEMO_ORDER.pickup : DEMO_ORDER.driver;
    // to = isTrip ? DEMO_ORDER.dropoff : DEMO_ORDER.pickup;
    // coordinates = isTrip ? DEMO_ORDER.tripRoute : DEMO_ORDER.toClientRoute;
    // console.info("trip = " + isTrip);
    // console.info("from = ");
    // console.info(from);
    // console.info("to = ");
    // console.info(to);

    removeDriverRoute();

    // await applyPoint(MarkerType.CLIENT_DEFAULT, [from.lon, from.lat]);
    // if (token !== routeRenderToken) {
    //     removeDriverRoute();
    //     return;
    // }

    await applyPoint(isTrip ? MarkerType.DESTINATION : MarkerType.CLIENT_WAITING, [to.lon, to.lat]);
    // if (token !== routeRenderToken) {
    //     removeDriverRoute();
    //     return;
    // }

    await showRoute(coordinates);
    // if (token !== routeRenderToken) {
    //     removeDriverRoute();
    // }
}

function updateRouteForState(nextState) {
    if (nextState === DRIVER_STATE.OFFER ||
        nextState === DRIVER_STATE.TO_CLIENT) {
        drawDriverRoute('to-client');
    } else if (nextState === DRIVER_STATE.IN_TRIP ||
        nextState === DRIVER_STATE.AT_CLIENT) {
        drawDriverRoute('in-trip');
    } else if (nextState === DRIVER_STATE.WAITING ||
        nextState === DRIVER_STATE.OFFLINE) {
        clearDriverRoute();
    }
}


function updateORderState(nextState) {
    if (nextState === DRIVER_STATE.OFFER) {
        renderOfferCard(order);
    }
    else if (nextState === DRIVER_STATE.TO_CLIENT) {
        renderActiveCard(order);
    }
}

function renderOfferCard(order) {
    driverElements.offerCard.querySelector('.offer-subtitle').textContent = `${toClientRoute.distanceDisplay} · ${toClientRoute.durationMinutes}`;
    driverElements.offerCard.querySelector('.offer-price').textContent = `${Math.trunc(order.request.paymentAmount)} ₽`;
    driverElements.offerCard.querySelector('.user-rating').textContent = order.rating;
    driverElements.offerCard.querySelector('#from-address').textContent = order.request.addressOtkuda.address;
    driverElements.offerCard.querySelector('#to-address').textContent = order.request.addressKuda.address;
    driverElements.offerCard.querySelector('.driver-class').textContent = order.tariffName;
}

function renderActiveCard(order) {
    driverElements.activeCard.querySelector('#order-status-text').textContent = 'В пути к клиенту';
    driverElements.activeCard.querySelector('.offer-price').textContent = `${Math.trunc(order.request.paymentAmount)} ₽`;
    driverElements.activeCard.querySelector('.client-avatar').textContent = order.clientName[0].toUpperCase();
    driverElements.activeCard.querySelector('.client-name').textContent = order.clientName;
    driverElements.activeCard.querySelector('.user-rating').textContent = order.rating;
    driverElements.activeCard.querySelector('#active-from-address').textContent = order.request.addressOtkuda.address;
    driverElements.activeCard.querySelector('#active-to-address').textContent = order.request.addressKuda.address;
    driverElements.activeCard.querySelector('.order-payment-value').textContent = order.paymentMethodName;
}

function completeTrip() {
    driverBalance += DEMO_ORDER.fare;
    driverOrdersCount += 1;

    updateDriverBalance();
    driverElements.completedFare.textContent = formatMoney(DEMO_ORDER.fare);

    setDriverState(DRIVER_STATE.COMPLETED);
}

function cancelTrip() {
    btnModalCancelOpen();
}

function skipCurrentOrder(orderId, isDriverSkip) {
    clearTimeout(offerTimer);
    setDriverState(DRIVER_STATE.WAITING);
    postToHost({ type: 'skipOrder', orderId:  orderId.toString(), isSkipDriver: isDriverSkip});
}


function initActiveOrderControls() {
    // setupHold(driverElements.arriveBtn, () => {
    // });

    driverElements.arriveBtn.addEventListener('click', () => {
        if (driverState === DRIVER_STATE.TO_CLIENT) {
            const from = turf.point(driverAddress.coords);
            const to = turf.point(order.request.addressOtkuda.coords);
            const distance = turf.distance(from, to, { units: 'meters' });
            console.info(distance);
            if (distance <= 100){
                postToHost({type: 'arrivedToClient'})
                setDriverState(DRIVER_STATE.AT_CLIENT);

            }
            else{
                ShowSnackbar(`До подачи: ${Math.round(distance)} м`)
            }
        }
    });


    driverElements.startBtn.addEventListener('click', () => {
        if (driverState === DRIVER_STATE.AT_CLIENT) {
            setDriverState(DRIVER_STATE.IN_TRIP);
        }
    });

    driverElements.finishBtn.addEventListener('click', () => {
        if (driverState === DRIVER_STATE.IN_TRIP) {
            completeTrip();
        }
    });

    driverElements.backBtn.addEventListener('click', () => {
        if (driverState === DRIVER_STATE.COMPLETED) {
            setDriverState(DRIVER_STATE.WAITING);
        }
    });

    driverElements.cancelBackBtn.addEventListener('click', () => {
        if (driverState === DRIVER_STATE.CANCELED) {
            setDriverState(DRIVER_STATE.WAITING);
        }
    });

    driverElements.cancelBtn.addEventListener('click', () => {
        if (driverState === DRIVER_STATE.TO_CLIENT ||
            driverState === DRIVER_STATE.AT_CLIENT) {
            cancelTrip();
        }
    });
}
