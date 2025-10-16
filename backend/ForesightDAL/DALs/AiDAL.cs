using ForesightDAL.DALs.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using ShopifySharp;
using System.Diagnostics;
using System.Text;

namespace ForesightDAL.DALs
{
    public class AiDAL : IAiDAL
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<AiDAL> _logger;

        public AiDAL(IConfiguration config, ILogger<AiDAL> logger)
        {
            _configuration = config;
            _logger = logger;
        }

        public Task<List<string>> GetProductRecommendations(string shopName, string productId, string environmentBasePath, int numberOfRecommendations = 10)
        {
            var tensorflowScript = Path.Combine(environmentBasePath, "Tensorflow", "NcfRecommenderModel-Predictor.py");
            var storeModelPath = Path.Combine(environmentBasePath, "TensorflowModels", shopName);
            var csvData = Path.Combine(environmentBasePath, "TensorflowModels", shopName, string.Concat(shopName, "_trainingData.csv"));
            var pythonLogFile = Path.Combine(environmentBasePath, "TensorflowModels", shopName, string.Concat(shopName, "_predictorlog.txt"));
            var pythonErrorLogFile = Path.Combine(environmentBasePath, "TensorflowModels", shopName, string.Concat(shopName, "_predictorerrorlog.txt"));

            var prediction = new List<PredictorResponse>();

            var response = RunPythonCommand(
                    tensorflowScript,
                    string.Format("{0} {1} {2}", storeModelPath, csvData, productId),
                    pythonLogFile,
                    pythonErrorLogFile
                );

            prediction = JsonConvert.DeserializeObject<List<PredictorResponse>>(response);

            if(prediction != null )
                return Task.FromResult(prediction.Select(x => x.ProductId).ToList());

            return Task.FromResult(new List<string>());
        }

        public Task<bool> ModelExists(string shopName, string environmentBasePath)
        {
            var storeModel = Path.Combine(environmentBasePath, "TensorflowModels", shopName, "model");

            return Task.FromResult(Directory.Exists(storeModel));
        }

        public async Task<bool> TrainRecommendationModel(string shopName, List<Order> shopOrderHistory, string environmentBasePath)
        {
            if (shopOrderHistory == null || !shopOrderHistory.Any())
                return false;

            try
            {
                var shopDirectory = Path.Combine(environmentBasePath, "TensorflowModels", shopName);
                var csvData = Path.Combine(shopDirectory, $"{shopName}_trainingData.csv");
                var pythonLogFile = Path.Combine(shopDirectory, $"{shopName}_traininglog.txt");
                var pythonErrorLogFile = Path.Combine(shopDirectory, $"{shopName}_trainingerrorlog.txt");
                var tensorflowScript = Path.Combine(environmentBasePath, "Tensorflow", "NcfRecommenderModel-Train.py");

                Directory.CreateDirectory(shopDirectory);

                _logger.LogInformation("Creating training data CSV for {ShopName} with {OrderCount} orders",
                    shopName, shopOrderHistory.Count);

                await CreateTrainingDataCsv(shopOrderHistory, csvData);

                _logger.LogInformation("Starting model training for {ShopName}", shopName);

                RunPythonCommand(
                    tensorflowScript,
                    $"{shopDirectory} {csvData}",
                    pythonLogFile,
                    pythonErrorLogFile
                );

                var modelPath = Path.Combine(shopDirectory, "model");
                return Directory.Exists(modelPath);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error training model for shop {ShopName}", shopName);
                return false;
            }
        }

        private async Task CreateTrainingDataCsv(List<Order> orders, string csvPath)
        {
            _logger.LogInformation("Starting CSV creation with {OrderCount} orders", orders.Count);

            foreach (var order in orders.Take(5))
            {
                _logger.LogInformation("Sample order: CreatedAt: {CreatedAt}, CustomerId: {CustomerId}, LineItemCount: {LineItemCount}",
                    order.CreatedAt,
                    order.Customer?.Id,
                    order.LineItems != null ? order.LineItems.Count() : 0);

                if (order.LineItems != null)
                {
                    foreach (var item in order.LineItems)
                    {
                        _logger.LogInformation("  Line item ProductId: {ProductId}", item.ProductId);
                    }
                }
            }

            var csvData = new StringBuilder();
            csvData.AppendLine("Date,CustomerID,ProductID,Liked,Purchased");

            var totalLines = 0;
            var processedOrders = 0;
            var skippedOrders = 0;
            var totalLineItems = 0;
            var processedLineItems = 0;

            foreach (var order in orders)
            {
                try
                {
                    if (!order.CreatedAt.HasValue || order.Customer?.Id == null)
                    {
                        skippedOrders++;
                        _logger.LogWarning("Skipping order - Missing data. CreatedAt: {CreatedAt}, HasCustomerId: {HasCustomerId}",
                            order.CreatedAt, order.Customer?.Id != null);
                        continue;
                    }

                    if (order.LineItems != null)
                    {
                        var currentOrderLineItems = order.LineItems.Count();
                        totalLineItems += currentOrderLineItems;

                        if (currentOrderLineItems > 0)
                        {
                            _logger.LogInformation("Processing order with {LineItemCount} line items. Raw items: {@LineItems}",
                                currentOrderLineItems,
                                order.LineItems.Select(l => new { l.ProductId, l.Title }));
                        }
                    }

                    foreach (var line in order.LineItems ?? Enumerable.Empty<LineItem>())
                    {
                        if (line.ProductId == 0)
                        {
                            _logger.LogWarning("Skipping line item - Invalid ProductId - Line item details: {@LineItem}", line);
                            continue;
                        }

                        csvData.AppendLine(
                            $"{order.CreatedAt.Value.ToString("yyyy-MM-dd")}," +
                            $"{order.Customer.Id}," +
                            $"{line.ProductId}," +
                            $"0,1");
                        totalLines++;
                        processedLineItems++;
                    }
                    processedOrders++;

                    if (processedOrders % 100 == 0)
                    {
                        _logger.LogInformation(
                            "CSV Creation Progress - Processed Orders: {ProcessedCount}/{TotalOrders}\n" +
                            "Total Line Items Found: {TotalLineItems}\n" +
                            "Processed Line Items: {ProcessedLineItems}\n" +
                            "CSV Lines Written: {LineCount}",
                            processedOrders, orders.Count, totalLineItems, processedLineItems, totalLines);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing order for CSV creation.");
                }
            }

            await File.WriteAllTextAsync(csvPath, csvData.ToString());

            _logger.LogInformation("CSV Creation Complete:\n" +
                "Total Orders: {TotalOrders}\n" +
                "Processed Orders: {ProcessedOrders}\n" +
                "Skipped Orders: {SkippedOrders}\n" +
                "Total Line Items Found: {TotalLineItems}\n" +
                "Processed Line Items: {ProcessedLineItems}\n" +
                "Total CSV Lines: {TotalLines}\n" +
                "CSV Path: {Path}",
                orders.Count, processedOrders, skippedOrders, totalLineItems, processedLineItems, totalLines, csvPath);
        }

        private string RunPythonCommand(string cmd, string args, string logPath, string errorLogPath)
        {
            ProcessStartInfo start = new ProcessStartInfo
            {
                FileName = _configuration.GetValue<string>("PythonExe"),
                Arguments = $"{cmd} {args}",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            var output = string.Empty;

            using (Process process = Process.Start(start))
            {
                using (StreamReader outputReader = process.StandardOutput)
                using (StreamReader errorReader = process.StandardError)
                {
                    output = outputReader.ReadToEnd();
                    string error = errorReader.ReadToEnd();

                    File.WriteAllText(logPath, output);
                    File.WriteAllText(errorLogPath, error);
                }

                process.WaitForExit();
            }

            return output;
        }
    }
}
