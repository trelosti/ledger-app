using Ledger.Domain;

namespace Ledger.Application;

public sealed record CompletedOperation(Suspense Suspense, bool IsReplay);
