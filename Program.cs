using System;
using System.Collections.Generic;
using System.Linq;

namespace ExchangeRatePortfolio
{
    // Asset class represents one foreign holding
    public class Asset
    {
        public string Currency { get; set; }
        public double Amount { get; set; }

        public Asset(string currency, double amount)
        {
            Currency = currency.ToUpper();
            Amount = amount;
        }
    }

    // FX rate record
    public class FXRate
    {
        public string Currency { get; set; }
        public DateTime Date { get; set; }
        public double Rate { get; set; } // conversion to home currency (e.g., USD)

        public FXRate(string currency, DateTime date, double rate)
        {
            Currency = currency.ToUpper();
            Date = date;
            Rate = rate;
        }
    }

    // Portfolio evaluator
    public class PortfolioEvaluator
    {
        private List<Asset> assets;
        private List<FXRate> rates;
        private DateTime valuationDate;
        private int maxStaleDays;

        public PortfolioEvaluator(List<Asset> assets, List<FXRate> rates,
                                  DateTime valuationDate, int maxStaleDays = 5)
        {
            this.assets = assets;
            this.rates = rates;
            this.valuationDate = valuationDate;
            this.maxStaleDays = maxStaleDays;
        }

        public void Evaluate()
        {
            var results = new List<(Asset asset, double? value)>();

            foreach (var asset in assets)
            {
                // Find the latest rate for this currency up to valuation date
                var latestRate = rates
                    .Where(r => r.Currency == asset.Currency && r.Date <= valuationDate)
                    .OrderByDescending(r => r.Date)
                    .FirstOrDefault();

                if (latestRate == null)
                {
                    Console.WriteLine($"⚠ No rate found for {asset.Currency}.");
                    results.Add((asset, null));
                    continue;
                }

                // Check for staleness
                if ((valuationDate - latestRate.Date).TotalDays > maxStaleDays)
                {
                    Console.WriteLine($"⚠ Stale rate for {asset.Currency} (last: {latestRate.Date.ToShortDateString()}).");
                    results.Add((asset, null));
                    continue;
                }

                // Convert to home currency
                double value = asset.Amount * latestRate.Rate;
                results.Add((asset, value));
            }

            // Sort by value (ignoring nulls)
            var sorted = results
                .Where(r => r.value.HasValue)
                .OrderByDescending(r => r.value)
                .ToList();

            Console.WriteLine("\nPortfolio Valuation:");
            double total = 0;
            foreach (var entry in sorted)
            {
                Console.WriteLine($"{entry.asset.Currency} {entry.asset.Amount} " +
                                  $"=> {entry.value.Value:F2} (home currency)");
                total += entry.value.Value;
            }

            Console.WriteLine($"Total Portfolio Value: {total:F2}");
        }
    }

    public static class Program
    {
        public static void Main()
        {
            // Example assets
            var assets = new List<Asset>
            {
                new Asset("EUR", 1000),
                new Asset("JPY", 200000),
                new Asset("GBP", 500)
            };

            // Example FX rates (home currency = USD)
            var rates = new List<FXRate>
            {
                new FXRate("EUR", new DateTime(2025, 8, 10), 1.1),
                new FXRate("EUR", new DateTime(2025, 8, 15), 1.12),
                new FXRate("JPY", new DateTime(2025, 8, 14), 0.0070),
                new FXRate("GBP", new DateTime(2025, 7, 30), 1.3) // stale
            };

            DateTime valuationDate = new DateTime(2025, 8, 16);
            PortfolioEvaluator evaluator = new PortfolioEvaluator(assets, rates, valuationDate, maxStaleDays: 10);
            evaluator.Evaluate();
        }
    }
}

