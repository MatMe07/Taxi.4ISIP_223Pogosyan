function renderDriverComingCard(){
    const card = clientElements.driverComingScreen;
    if (!card || !SendClientAcceptOrder) return;

    const data = SendClientAcceptOrder;
    const find = selector => card.querySelector(selector);

    find('.timeToBe').textContent = `Через ~${selectTariff.time} приедет`;
    find('.vehicleInfo').textContent = data.vehicleColor ?? '';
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

function updateORderState(nextState){
    if (nextState === CLIENT_STATE.DRIVER_COMING){
        renderDriverComingCard();
        postToHost({type: 'getDriverRoute'})
    }
}
