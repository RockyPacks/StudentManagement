using System.Threading.Tasks;
using Havoc.Application.Common.Models;

namespace Havoc.Application.Common.Interfaces;

public interface IUiGeneratorService
{
    Task<UiTheme> GenerateThemeAsync(string profession);
}
