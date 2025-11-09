using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using FinanceApp.Application.Data;
using FinanceApp.Application.Repositories;
using FinanceApp.Domain;

namespace FinanceApp.Application.Importing;

public interface IFinanceDataImportService
{
    FinanceDataSnapshot ImportFromFile(string path);
    void Apply(FinanceDataSnapshot snapshot);
}

public class FinanceDataImportService : IFinanceDataImportService
{
    private readonly IFinanceDataImporterFactory _factory;
    private readonly IFinanceRepository _repository;

    public FinanceDataImportService(IFinanceDataImporterFactory factory, IFinanceRepository repository)
    {
        _factory = factory;
        _repository = repository;
    }

    public FinanceDataSnapshot ImportFromFile(string path)
    {
        var format = GetFormatFromPath(path);
        var content = File.ReadAllText(path);
        return Import(format, content);
    }

    public void Apply(FinanceDataSnapshot snapshot)
    {
        var existingAccounts = _repository.GetAccounts();
        var existingCategories = _repository.GetCategories();
        var existingOperations = _repository.GetOperations();

        var accountMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var a in existingAccounts) accountMap[a.Name] = a.Id;

        string CatKey(string name, CategoryType type) => $"{name}|{type}";
        var categoryMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var c in existingCategories) categoryMap[CatKey(c.Name, c.Type)] = c.Id;

        foreach (var acc in snapshot.Accounts)
        {
            if (!accountMap.ContainsKey(acc.Name))
            {
                var added = _repository.AddAccount(acc.Name, acc.Currency);
                accountMap[added.Name] = added.Id;
            }
        }

        foreach (var cat in snapshot.Categories)
        {
            var key = CatKey(cat.Name, cat.Type);
            if (!categoryMap.ContainsKey(key))
            {
                var added = _repository.AddCategory(cat.Name, cat.Type);
                categoryMap[CatKey(added.Name, added.Type)] = added.Id;
            }
        }

        bool IsSameOp(Operation e, int accId, int catId, OperationType type, decimal amount, DateOnly date, string? descr) =>
            e.AccountId == accId &&
            e.CategoryId == catId &&
            e.Type == type &&
            e.Amount == amount &&
            e.Date == date &&
            string.Equals(e.Description ?? "", descr ?? "", StringComparison.Ordinal);

        foreach (var op in snapshot.Operations)
        {
            var srcAcc = snapshot.Accounts.First(a => a.Id == op.AccountId);
            var srcCat = snapshot.Categories.First(c => c.Id == op.CategoryId);

            var targetAccId = accountMap[srcAcc.Name];
            var targetCatId = categoryMap[CatKey(srcCat.Name, srcCat.Type)];

            var exists = existingOperations.Any(e => IsSameOp(e, targetAccId, targetCatId, op.Type, op.Amount, op.Date, op.Description));
            if (!exists)
            {
                _repository.AddOperation(targetAccId, targetCatId, op.Type, op.Amount, op.Date, op.Description);
            }
        }
    }

    private FinanceDataSnapshot Import(string format, string content)
    {
        var importer = _factory.Create(format);
        return importer.Import(content);
    }

    private static string GetFormatFromPath(string path)
    {
        var extension = Path.GetExtension(path);
        if (string.IsNullOrWhiteSpace(extension))
            throw new NotSupportedException("Не удалось определить формат файла");

        return extension.TrimStart('.').ToLowerInvariant() switch
        {
            "csv" => "csv",
            "json" => "json",
            "yaml" => "yaml",
            "yml" => "yaml",
            _ => throw new NotSupportedException($"Формат '{extension}' не поддерживается")
        };
    }
}
