using System.Collections.Generic;
using System.Linq;
using FinanceApp.Application.Repositories;
using FinanceApp.Domain;

namespace FinanceApp.Application.Analytics;

public class AnalyticsService : IAnalyticsService
{
    private readonly IFinanceRepository _repository;

    public AnalyticsService(IFinanceRepository repository)
    {
        _repository = repository;
    }

    public AccountBalanceSummary GetAccountBalance(int accountId)
    {
        var account = _repository.GetAccount(accountId);
        var ops = _repository.GetOperationsForAccount(accountId);
        var balance = ops.Sum(o => o.Type == OperationType.Income ? o.Amount : -o.Amount);
        return new AccountBalanceSummary(account.Id, account.Name, balance);
    }

    public IncomeExpenseSummary GetIncomeExpense(int accountId, DateOnly? from = null, DateOnly? to = null)
    {
        var ops = FilterOperations(accountId, from, to);
        var income = ops.Where(o => o.Type == OperationType.Income).Sum(o => o.Amount);
        var expense = ops.Where(o => o.Type == OperationType.Expense).Sum(o => o.Amount);
        return new IncomeExpenseSummary(income, expense);
    }

    public IReadOnlyCollection<CategoryTotal> GetTotalsByCategory(int accountId, DateOnly? from = null, DateOnly? to = null)
    {
        var ops = FilterOperations(accountId, from, to).ToArray();
        var categories = _repository.GetCategories().ToDictionary(c => c.Id);
        return ops
            .GroupBy(o => o.CategoryId)
            .Select(g =>
            {
                var category = categories[g.Key];
                var income = g.Where(o => o.Type == OperationType.Income).Sum(o => o.Amount);
                var expense = g.Where(o => o.Type == OperationType.Expense).Sum(o => o.Amount);
                return new CategoryTotal(category.Id, category.Name, income, expense);
            })
            .OrderByDescending(t => t.Net)
            .ToArray();
    }

    private IEnumerable<Operation> FilterOperations(int accountId, DateOnly? from, DateOnly? to)
    {
        return _repository.GetOperationsForAccount(accountId)
            .Where(o => (!from.HasValue || o.Date >= from) && (!to.HasValue || o.Date <= to));
    }

    public IReadOnlyDictionary<DateOnly, decimal> GetNetByDates(int accountId, DateOnly? from = null, DateOnly? to = null)
    {
        var ops = FilterOperations(accountId, from, to);
        return ops
            .GroupBy(o => o.Date)
            .OrderBy(g => g.Key)
            .ToDictionary(g => g.Key, g => g.Sum(o => o.Type == OperationType.Income ? o.Amount : -o.Amount));
    }
}
