// SPDX-License-Identifier: MIT
pragma solidity 0.8.28;

contract EventTickets {
    enum Phase { Sales, Admission, Finished, Cancelled }
    enum Ticket { None, Active, Used, Refunded }

    error InvalidEvent();
    error OrganizerOnly();
    error ValidatorOnly();
    error WrongPhase(Phase expected, Phase actual);
    error WrongTicket(Ticket expected, Ticket actual);
    error StaffCannotBuy();
    error WrongPrice(uint256 expected, uint256 supplied);
    error SoldOut();
    error NoProceeds();
    error PaymentFailed();

    event PhaseChanged(Phase phase);
    event TicketPurchased(address indexed attendee, uint256 price);
    event TicketValidated(address indexed attendee);
    event TicketRefunded(address indexed attendee, uint256 amount);
    event ProceedsWithdrawn(address indexed organizer, uint256 amount);

    address public immutable organizer;
    address public immutable validator;
    uint256 public immutable ticketPrice;
    uint256 public immutable capacity;
    string public eventName;

    Phase public phase;
    uint256 public ticketsSold;
    uint256 public escrow;
    mapping(address => Ticket) public tickets;

    constructor(string memory name, uint256 price, uint256 seats, address gateValidator) {
        if (bytes(name).length == 0 || price == 0 || seats == 0) {
            revert InvalidEvent();
        }
        if (gateValidator == address(0) || gateValidator == msg.sender) {
            revert InvalidEvent();
        }

        eventName = name;
        organizer = msg.sender;
        validator = gateValidator;
        ticketPrice = price;
        capacity = seats;
    }

    modifier onlyOrganizer() {
        if (msg.sender != organizer) revert OrganizerOnly();
        _;
    }

    modifier inPhase(Phase expected) {
        if (phase != expected) revert WrongPhase(expected, phase);
        _;
    }

    function buyTicket() external payable inPhase(Phase.Sales) {
        if (msg.sender == organizer || msg.sender == validator) revert StaffCannotBuy();
        if (msg.value != ticketPrice) revert WrongPrice(ticketPrice, msg.value);
        _requireTicket(msg.sender, Ticket.None);
        if (ticketsSold == capacity) revert SoldOut();

        tickets[msg.sender] = Ticket.Active;
        ticketsSold += 1;
        escrow += msg.value;
        emit TicketPurchased(msg.sender, msg.value);
    }

    function openAdmission() external onlyOrganizer inPhase(Phase.Sales) {
        phase = Phase.Admission;
        emit PhaseChanged(phase);
    }

    function validateTicket(address attendee) external inPhase(Phase.Admission) {
        if (msg.sender != validator) revert ValidatorOnly();
        _requireTicket(attendee, Ticket.Active);

        tickets[attendee] = Ticket.Used;
        emit TicketValidated(attendee);
    }

    function finishEvent() external onlyOrganizer inPhase(Phase.Admission) {
        phase = Phase.Finished;
        emit PhaseChanged(phase);
    }

    function cancelEvent() external onlyOrganizer inPhase(Phase.Sales) {
        phase = Phase.Cancelled;
        emit PhaseChanged(phase);
    }

    function claimRefund() external inPhase(Phase.Cancelled) {
        _requireTicket(msg.sender, Ticket.Active);

        tickets[msg.sender] = Ticket.Refunded;
        escrow -= ticketPrice;
        _sendPayment(msg.sender, ticketPrice);
        emit TicketRefunded(msg.sender, ticketPrice);
    }

    function withdrawProceeds() external onlyOrganizer inPhase(Phase.Finished) {
        uint256 amount = escrow;
        if (amount == 0) revert NoProceeds();

        escrow = 0;
        _sendPayment(organizer, amount);
        emit ProceedsWithdrawn(organizer, amount);
    }

    function _requireTicket(address attendee, Ticket expected) private view {
        Ticket actual = tickets[attendee];
        if (actual != expected) revert WrongTicket(expected, actual);
    }

    function _sendPayment(address recipient, uint256 amount) private {
        (bool paid, ) = payable(recipient).call{value: amount}("");
        if (!paid) revert PaymentFailed();
    }
}
