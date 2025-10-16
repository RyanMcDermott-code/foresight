using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ForesightServices.Helpers
{
    public static class DataValidationHelpers
    {
        public static bool IsValidGuid(Guid guid)
        {
            return guid != Guid.Empty;
        }

        public static bool IsValidDate(DateTime date)
        {
            return date != default && date > new DateTime(1900, 1, 1) && date < DateTime.Now.AddYears(100);
        }

        public static bool IsValidQuantity(int quantity)
        {
            return quantity > 0;
        }

        public static bool IsValidIdInt(int id)
        {
            return id > 0;
        }

        public static bool IsValidString(string stringToValidate)
        {
            return !string.IsNullOrEmpty(stringToValidate);
        }

        public static bool IsMatchingGuid(Guid id1, Guid id2)
        {
            return id1 == id2;
        }

        public static bool IsValidIdString(string shopifyCustomerId)
        {
            return !string.IsNullOrEmpty(shopifyCustomerId);
        }
    }
    public static class DateFormatter
    {
        public static string TransformDateFormat(string input)
        {
            if (DateTime.TryParse(input, out DateTime date))
            {
                return date.ToString("M/d/yyyy", System.Globalization.CultureInfo.InvariantCulture);
            }
            return input;
        }

        public static string TransformDateFromDateTime(DateTime date)
        {
            return date.ToString("M/d/yyyy", System.Globalization.CultureInfo.InvariantCulture);
        }

        public static string TransformCsvDates(string csvContent)
        {
            var lines = csvContent.Split('\n');
            if (lines.Length <= 1) return csvContent;

            var result = new List<string> { lines[0] };

            for (int i = 1; i < lines.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i])) continue;

                var columns = lines[i].Split(',');
                if (columns.Length > 0)
                {
                    columns[0] = TransformDateFormat(columns[0]);
                    result.Add(string.Join(",", columns));
                }
            }

            return string.Join("\n", result);
        }
    }
}
