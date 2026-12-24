namespace Ledger.Domain;

public enum LedgerError
{
    InvalidAmount,
    InsufficientFunds,
    ReferenceConflict,
    UnknownReference,
    IncompatibleState
}
