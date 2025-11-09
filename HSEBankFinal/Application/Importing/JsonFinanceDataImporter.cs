using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace FinanceApp.Application.Importing;

public class JsonFinanceDataImporter : FinanceDataImporter
{
    protected override RawFinanceData Parse(string content)
    {
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() }
        };

        var root = JsonSerializer.Deserialize<JsonFinanceModel>(content, options)
                   ?? throw new FormatException("Invalid JSON");

        var accounts = new List<RawAccount>();
        var categories = new List<RawCategory>();
        var accountIdToName = new Dictionary<int, string>();
        var categoryIdToName = new Dictionary<int, string>();

        if (root.Accounts != null)
        {
            foreach (var a in root.Accounts)
            {
                if (string.IsNullOrWhiteSpace(a.Name)) throw new FormatException("Account name is required");
                if (string.IsNullOrWhiteSpace(a.Currency)) throw new FormatException("Account currency is required");
                accounts.Add(new RawAccount(a.Name, a.Currency));
                if (a.Id is not null) accountIdToName[a.Id.Value] = a.Name;
            }
        }

        if (root.Categories != null)
        {
            foreach (var c in root.Categories)
            {
                if (string.IsNullOrWhiteSpace(c.Name)) throw new FormatException("Category name is required");
                categories.Add(new RawCategory(c.Name, c.Type));
                if (c.Id is not null) categoryIdToName[c.Id.Value] = c.Name;
            }
        }

        var operations = new List<RawOperation>();
        if (root.Operations != null)
        {
            foreach (var o in root.Operations)
            {
                var accountName = o.Account ?? (o.AccountId is not null && accountIdToName.TryGetValue(o.AccountId.Value, out var an) ? an : null)
                                  ?? throw new FormatException("Operation account is required");
                var categoryName = o.Category ?? (o.CategoryId is not null && categoryIdToName.TryGetValue(o.CategoryId.Value, out var cn) ? cn : null)
                                   ?? throw new FormatException("Operation category is required");
                if (string.IsNullOrWhiteSpace(o.Date)) throw new FormatException("Operation date is required");
                var date = DateOnly.ParseExact(o.Date, "dd-MM-yyyy", CultureInfo.InvariantCulture);
                operations.Add(new RawOperation(accountName, categoryName, o.Type, o.Amount, date, o.Description));
            }
        }

        return new RawFinanceData(accounts, categories, operations);
    }

    private sealed record JsonFinanceModel(
        JsonAccountModel[]? Accounts,
        JsonCategoryModel[]? Categories,
        JsonOperationModel[]? Operations);

    private sealed record JsonAccountModel(
        int? Id,
        string Name,
        string Currency,
        decimal? Balance);

    private sealed record JsonCategoryModel(
        int? Id,
        string Name,
        Domain.CategoryType Type);

    private sealed record JsonOperationModel(
        int? Id,
        string? Account,
        string? Category,
        int? AccountId,
        int? CategoryId,
        Domain.OperationType Type,
        decimal Amount,
        string Date,
        string? Description);
}
