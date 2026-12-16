class PaymentMethod{
    constructor(id, name, pathIcon){
        this.id = id; 
        this.name = name;
        this.pathIcon = pathIcon;
    }
}
function btnClickConfrim() {
    // console.info(addressOtkuda);
    // console.info(addressKuda);
    // console.info(selectTariff)
    if (addressKuda === null) {
        ShowSnackbar("Укажите, куда вы едете");
        clientElements.searchInput2.focus();
        clientElements.searchInput2.classList.add('input-error');
        return;
    }
    postToHost({
            "type": 'createNewOrder', 
            // "addressKuda":addressKuda,
            // "addressOtkuda":addressOtkudacreateNewOrder,
            "selectTariff":selectTariff.id.toString(),
            "paymentId":selectedPaymentMethod.toString(),
            "paymentAmount": selectTariff.price.toString()
        });
}

function resetAssessmentUI() {
    const ratingInputs = document.querySelectorAll('input[name="fst"]');
    ratingInputs.forEach(input => {
        input.checked = input.disabled;
    });
}


function resetOrderFieldsToCurrentLocation() {
    const prevAddress = addressKuda;
    const prevCoord = addressKudaCoordAddress ? { lat: addressKudaCoordAddress.lat, lon: addressKudaCoordAddress.lon } : null;

    addressKuda = null;
    addressKudaCoordAddress = null;
    clientTripRoute = null;
    selectTariff = null;
    tariffsList = [];
    IsSearchInput1 = false;

    addressOtkuda = prevAddress;
    addressOtkudaCoord = prevCoord;
    addressUser = prevCoord ? { lat: prevCoord.lat, lon: prevCoord.lon } : null;

    if (clientElements.searchInput) {
        clientElements.searchInput.value = prevAddress ?? '';
    }
    if (clientElements.placeholderSearch1) {
        clientElements.placeholderSearch1.classList.toggle('active', !!prevAddress);
        clientElements.placeholderSearch1.classList.remove('hidden');
    }
    if (clientElements.searchInput2) {
        clientElements.searchInput2.value = '';
        clientElements.searchInput2.classList.remove('input-error');
    }
    if (clientElements.placeholderSearch2) {
        clientElements.placeholderSearch2.classList.remove('active', 'hidden');
    }

    clearOrderRouteAndMarkers();
    if (addressOtkudaCoord) {
        applyPoint(MarkerType.CLIENT_DEFAULT, [addressOtkudaCoord.lon, addressOtkudaCoord.lat], true);
    }

    showTariffsSkeleton();
    postToHost({ type: 'updateTariffs' });
}

function btnConfirmAssess() {
    if (clientState !== CLIENT_STATE.ARRIVED) return;

    const checked = document.querySelector('input[name="fst"]:checked:not(:disabled)');
    const rating = checked ? checked.value : "-1";

    postToHost({ type: 'assessDriver', rating: rating });

    resetOrderUiAfterCancel();
    resetOrderFieldsToCurrentLocation();
    setClientState(CLIENT_STATE.ORDER);
}

function resetOrderUiAfterCancel(isCancel = false) {
    stopWaitingAnimation();
    clearOrderRouteAndMarkers(isCancel);
    resetTransientOrderData();
    resetAssessmentUI();
}

function leaveCanceledToOrder() {
    // resetOrderUiAfterCancel(true);
    // focusClientAfterCancel();
    showTariffsSkeleton();
    postToHost({ type: 'updateTariffs' });
    setClientState(CLIENT_STATE.ORDER);
}

function btnConfirmCancelOrder() {
    leaveCanceledToOrder();
}


function init_RBPaymentMethod() {
    const PaymentMethodListElement = clientElements.paymentList;
    // console.info(PaymentMethodList);    

    // PaymentMethodList.childNodes.forEach(method=>{   
    //     // console.info(method);
    // });

    PaymentMethodListElement.addEventListener('click', (event) => {
        const clickedRadio = event.target.closest('.payment-row');
        // console.info(clickedRadio);

        PaymentMethodListElement.querySelectorAll('.payment-row').forEach(radioBtn => {
            radioBtn.classList.remove("selected");
        });
        clickedRadio.classList.add("selected");
        selectedPaymentMethod = clickedRadio.dataset.method;
        // console.info(outputFieldPayMethod);
        clientElements.methodPayment.textContent = PaymentMethodList.find(p=>p.id==selectedPaymentMethod).name;
        // console.info
        postToHost({type:'changePaymentMethod',selectedPaymentMethodId: selectedPaymentMethod});
        closeModel();
    });
}

function UpdateRBPaymentMethod() {
    const btnPaymentMethod = clientElements.btnPaymentMethod;
    btnPaymentMethod.style.display = "block";
    const PaymentMethodListElement = clientElements.paymentList;
    var innerHtml = ``;
    var ClassSelected = "";
    PaymentMethodList.forEach(element => {
        // console.info(element);
        // console.info(selectedPaymentMethod);
        if (selectedPaymentMethod === element.id){
            // console.info(selectedPaymentMethod);
            ClassSelected = "selected";
        }
        else {
            ClassSelected = "";
        }
        innerHtml += `
                    <div class="payment-row ${ClassSelected}" data-method="${element.id}">
                        <div class="payment-info">
                            <img src="${element.pathIcon}" alt="${element.name}" class="payment-icon">
                            <span class="payment-name">${element.name}</span>
                        </div>
                        <div class="custom-radio"></div>
                    </div>
        `;
        clientElements.methodPayment.textContent = PaymentMethodList.find(p=>p.id==selectedPaymentMethod).name;

        // console.info(innerHtml);
    });
    PaymentMethodListElement.innerHTML = innerHtml;
}


function btnModelOpen() {
    clientElements.modal.classList.add("open");
}

function closeModel() {
    clientElements.modal.classList.remove("open");
    // console.info(selectedPaymentMethod);
}

function ShowSnackbar(message) {
    var x = clientElements.snackbar;
    x.innerHTML = `<span>${message}</span>`;
    x.className = "show";
    setTimeout(function () { x.className = x.className.replace("show", ""); }, 3000);
}


function btnModalWaitOpen(){
    clientElements.modalWait.classList.add("open");
}

function closeWaitingCancelModal() {
    clientElements.modalWait.classList.remove("open");
}

function btnCloseModalWait() {
    closeWaitingCancelModal();
}

function requestOrderCancel() {
    const orderId = CurrentOrder?.toString();
    closeWaitingCancelModal();
    applyOrderCanceled(undefined, true)
    if (orderId) {
        postToHost({ type: 'cancelOrder', orderId });
    }
}

function applyOrderCanceled(payload = {}, isCancel = false) {
    if (clientState === CLIENT_STATE.CANCELED && !CurrentOrder) return;
    if (payload.orderId && CurrentOrder && String(payload.orderId) !== String(CurrentOrder)) return;

    closeWaitingCancelModal();
    resetOrderUiAfterCancel(isCancel);
    showTariffsSkeleton();
    focusClientAfterCancel();
    postToHost({ type: 'updateTariffs' });
    setClientState(CLIENT_STATE.CANCELED);
    if (payload?.title != null){
        canceled_screen.querySelector('.canceled-title').textContent = payload.title ;
        canceled_screen.querySelector('.canceled-subtitle').textContent = payload.subtitle;

    }
}
