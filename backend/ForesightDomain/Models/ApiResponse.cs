using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ForesightDomain.Models
{
    public class ApiResponse<T>
    {
        public bool IsSuccessful { get; set; }
        public string Message { get; set; }
        public T Data { get; set; }

        public ApiResponse(T data, bool isSuccessful, string message)
        {
            Data = data;
            IsSuccessful = isSuccessful;
            Message = message;
        }
    }
}
