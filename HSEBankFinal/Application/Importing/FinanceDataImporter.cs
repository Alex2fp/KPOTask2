using System;
using System.Collections.Generic;
using System.Linq;
using FinanceApp.Application.Data;
using FinanceApp.Domain;

namespace FinanceApp.Application.Importing;

public abstract class FinanceDataImporter
{
    public FinanceDataSnapshot Import(string content)
    {
        var raw = Parse(content);
        Validate(raw);
        return CreateSnapshot(raw);
    }

    protected abstract RawFinanceData Parse(string content);

    protected virtual void Validate(RawFinanceData raw)
    {
        if (raw is null) throw new ArgumentNullException(nameof(raw));
        if (raw.Accounts is null || raw.Categories is null || raw.Operations is null)
            throw new FormatException("Invalid data");
        foreach (var a in raw.Accounts)
        {
            if (string.IsNullOrWhiteSpace(a.Name)) throw new FormatException("Account name is required");
            if (string.IsNullOrWhiteSpace(a.Currency)) throw new FormatException("Account currency is required");
        }
        foreach (var c in raw.Categories)
        {
            if (string.IsNullOrWhiteSpace(c.Name)) throw new FormatException("Category name is required");
        }
        foreach (var o in raw.Operations)
        {
            if (string.IsNullOrWhiteSpace(o.AccountName)) throw new FormatException("Operation account is required");
            if (string.IsNullOrWhiteSpace(o.CategoryName)) throw new FormatException("Operation category is required");
            if (o.Amount < 0) throw new FormatException("Operation amount must be non-negative");
        }
    }

    protected virtual FinanceDataSnapshot CreateSnapshot(RawFinanceData raw)
    {
        var accounts = new List<BankAccount>();
        var categories = new List<Category>();
        var operations = new List<Operation>();

        var accountIdByName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var categoryIdByKey = new Dictionary<(string, CategoryType), int>();

        foreach (var a in raw.Accounts.DistinctBy(x => x.Name, StringComparer.OrdinalIgnoreCase))
        {
            var id = accounts.Count;
            accounts.Add(new BankAccount(id, a.Name, a.Currency));
            accountIdByName[a.Name] = id;
        }

        foreach (var c in raw.Categories.DistinctBy(x => (x.Name, x.Type)))
        {
            var id = categories.Count;
            categories.Add(new Category(id, c.Name, c.Type));
            categoryIdByKey[(c.Name, c.Type)] = id;
        }

        foreach (var o in raw.Operations)
        {
            if (!accountIdByName.TryGetValue(o.AccountName, out var accId))
            {
                accId = accounts.Count;
                accounts.Add(new BankAccount(accId, o.AccountName, "RUB"));
                accountIdByName[o.AccountName] = accId;
            }

            var catKey = (o.CategoryName, o.Type == OperationType.Income ? CategoryType.Income : CategoryType.Expense);
            if (!categoryIdByKey.TryGetValue(catKey, out var catId))
            {
                catId = categories.Count;
                categories.Add(new Category(catId, o.CategoryName, catKey.Item2));
                categoryIdByKey[catKey] = catId;
            }

            var id = operations.Count;
            operations.Add(new Operation(id, accId, catId, o.Type, o.Amount, o.Date, o.Description));
        }

        return new FinanceDataSnapshot(accounts, categories, operations);
    }

    protected record RawFinanceData(
        IReadOnlyCollection<RawAccount> Accounts,
        IReadOnlyCollection<RawCategory> Categories,
        IReadOnlyCollection<RawOperation> Operations);

    protected record RawAccount(string Name, string Currency);

    protected record RawCategory(string Name, CategoryType Type);

    protected record RawOperation(
        string AccountName,
        string CategoryName,
        OperationType Type,
        decimal Amount,
        DateOnly Date,
        string? Description);
}

static class DistinctByExtensions
{
    public static IEnumerable<TSource> DistinctBy<TSource, TKey>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector) =>
        source.DistinctBy(keySelector, EqualityComparer<TKey>.Default);

    public static IEnumerable<TSource> DistinctBy<TSource, TKey>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector, IEqualityComparer<TKey> comparer)
    {
        var seen = new HashSet<TKey>(comparer);
        foreach (var element in source)
        {
            if (seen.Add(keySelector(element)))
                yield return element;
        }
    }
}
