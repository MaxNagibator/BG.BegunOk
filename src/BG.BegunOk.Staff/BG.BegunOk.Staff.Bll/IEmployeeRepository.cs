namespace BG.BegunOk.Staff.Bll;

public interface IEmployeeRepository
{
    Task<IReadOnlyList<EmployeeCard>> ImportAndListAsync(Employee[] accounts, CancellationToken ct);
    Task ImportAsync(Employee account, CancellationToken ct);
    Task<AuthResult> SetStatusAsync(Guid id, bool disabled, Func<Task<AuthResult>> updateAccount, CancellationToken ct);
    Task CheckReadinessAsync(CancellationToken ct);
}
