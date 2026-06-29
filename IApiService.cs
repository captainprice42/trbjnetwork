using System.Threading.Tasks;
using BJlauncherdemo.Models;

namespace BJlauncherdemo.Services;

public interface IApiService
{
    Task<ActivationResponse> ActivateKeyAsync(string key, string hwid);
}