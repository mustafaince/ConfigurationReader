using ConfigurationReaderAdmin.Data;
using ConfigurationReaderAdmin.Models;
using ConfigurationReaderAdmin.Services;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace ConfigurationReaderAdmin.Controllers;

public sealed class ConfigurationsController : Controller
{
    private readonly ConfigurationRepository _repository;
    private readonly ConfigurationChangeNotifier _notifier;

    public ConfigurationsController(ConfigurationRepository repository, ConfigurationChangeNotifier notifier)
    {
        _repository = repository;
        _notifier = notifier;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        return View(await CreateViewModelAsync(cancellationToken).ConfigureAwait(false));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        CreateConfigurationInput newConfiguration,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View("Index", await CreateViewModelAsync(cancellationToken, newConfiguration).ConfigureAwait(false));
        }

        try
        {
            await _repository.CreateAsync(newConfiguration, cancellationToken).ConfigureAwait(false);
            SetSuccess(newConfiguration.ApplicationName, newConfiguration.Name, "created");
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            TempData["ErrorMessage"] = "This key already exists for the selected application.";
        }
        catch (Exception exception)
        {
            TempData["ErrorMessage"] = exception.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(
        UpdateConfigurationInput editedConfiguration,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Please check the edited record values.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var updated = await _repository.UpdateAsync(editedConfiguration, cancellationToken)
                .ConfigureAwait(false);

            if (!updated)
            {
                TempData["ErrorMessage"] = "This record was changed by someone else. Reload and try again.";
                return RedirectToAction(nameof(Index));
            }

            SetSuccess(editedConfiguration.ApplicationName, editedConfiguration.Name, "updated");
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            TempData["ErrorMessage"] = "This key already exists for the selected application.";
        }
        catch (Exception exception)
        {
            TempData["ErrorMessage"] = exception.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<ConfigurationsIndexViewModel> CreateViewModelAsync(
        CancellationToken cancellationToken,
        CreateConfigurationInput? newConfiguration = null)
    {
        return new ConfigurationsIndexViewModel
        {
            Items = await _repository.ListAsync(cancellationToken).ConfigureAwait(false),
            NewConfiguration = newConfiguration ?? new CreateConfigurationInput()
        };
    }

    private void SetSuccess(string applicationName, string key, string action)
    {
        var notified = _notifier.TryNotify(applicationName, key);
        TempData["StatusMessage"] = notified
            ? $"Configuration '{key}' was {action} and cache refresh was published."
            : $"Configuration '{key}' was {action}. RabbitMQ publish failed; timer refresh will still pick it up.";
    }
}
