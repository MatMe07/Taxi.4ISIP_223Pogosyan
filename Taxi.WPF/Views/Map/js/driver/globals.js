const DRIVER_STATE = Object.freeze({
    OFFLINE: 'offline',
    WAITING: 'waiting',
    OFFER: 'offer',
    TO_CLIENT: 'to-client',
    AT_CLIENT: 'at-client',
    IN_TRIP: 'in-trip',
    COMPLETED: 'completed',
    CANCELED: 'canceled'
});

const OFFER_DELAY = 5000;

let order = new Order();

let driverState = DRIVER_STATE.OFFLINE;
let driverBalance = 154.75;
let driverOrdersCount = 4;
let offerTimer = null;
let driverStatusOnline = false;
let linePending = false;
let linePendingTimeout = null;
let driverAddress = new Address();
let IsDriverNotBusy = true;

let toClientRoute = new RouteInfo();


let driverIsAllowed = true;
let messageIsAllowed = null;

const holdCleanups = [];
const driverElements = {};
