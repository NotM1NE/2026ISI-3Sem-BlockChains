// SPDX-License-Identifier: MIT
pragma solidity 0.8.28;

enum Phase { Sales, Admission, Finished, Cancelled }
enum Ticket { None, Active, Used, Refunded }

error WrongPhase(Phase expected, Phase actual);
event PhaseChanged(Phase phase);