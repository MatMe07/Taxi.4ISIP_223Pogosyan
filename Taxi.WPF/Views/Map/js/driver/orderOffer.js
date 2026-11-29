

function initOrderOfferControls() {
    // setupHold(driverElements.acceptBtn, () => {
    //     if (driverState === DRIVER_STATE.OFFER) {
    //         setDriverState(DRIVER_STATE.TO_CLIENT);
    //     }
    // });

    driverElements.acceptBtn.addEventListener('click', () => {
        if (driverState === DRIVER_STATE.OFFER) {
            postToHost({type:'takeOrder', orderId:order.id.toString()})
            setDriverState(DRIVER_STATE.TO_CLIENT);
        }
    });
    driverElements.skipBtn.addEventListener('click', () => {
        if (driverState === DRIVER_STATE.OFFER) {
            setDriverState(DRIVER_STATE.WAITING);
            skipCurrentOrder(order.id, true);
        }
    });
}
