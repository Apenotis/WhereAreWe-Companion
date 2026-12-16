#nullable enable
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Windows;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private MapperUpdates.Offer? mapperOffer;
    private readonly CancellationTokenSource updateLifetime = new();

    private void StartMapperUpdateCheck()
    {
        // Real UI only: isolated adapter checks raise Loaded on a window they never show.
        if (!CompanionBuild.IsLocalTest && IsVisible && string.Equals(preferencesPath, SettingsPath, StringComparison.OrdinalIgnoreCase))
            _ = CheckMapperUpdateAsync(false);
    }

    private void UpdateMapperUpdateButton()
    {
        MapperVersionLabel.Text = "v" + MapperUpdates.CurrentVersion.ToString(3) +
            (CompanionBuild.IsLocalTest ? Ui(" · Testbuild", " · Test build") : "");
        MapperVersionLabel.ToolTip = Ui("Installierte Companion-Version: ", "Installed Companion version: ") +
            CompanionBuild.DisplayVersion;
        MapperUpdateButton.Content = Ui("Updates", "Updates");
        MapperUpdateHint.Visibility = mapperOffer == null ? Visibility.Collapsed : Visibility.Visible;
        if (mapperOffer != null)
            MapperUpdateHint.Content = Ui($"Update {mapperOffer.Version}", $"Update {mapperOffer.Version}");
        MapperUpdateHint.ToolTip = Ui("Änderungen anzeigen und über die Installation entscheiden", "View changes and decide whether to install");
        MapperUpdateButton.ToolTip = Ui("Nach freigegebenen Mapper-Updates suchen", "Check for approved Mapper updates");
    }

    private async void OnMapperUpdateClick(object sender, RoutedEventArgs e)
    {
        if (mapperOffer == null)
        {
            await CheckMapperUpdateAsync(true);
            return;
        }

        await OfferMapperUpdateAsync(mapperOffer);
    }

    private async Task OfferMapperUpdateAsync(MapperUpdates.Offer offer)
    {
        if (closed || !IsVisible || !MapperUpdateButton.IsEnabled) return;
        MapperUpdateButton.IsEnabled = MapperUpdateHint.IsEnabled = false;
        var dialog = new MapperUpdateDialog(offer, settings.EnglishUi) { Owner = this };
        if (dialog.ShowDialog() != true)
        {
            if (!closed) MapperUpdateButton.IsEnabled = MapperUpdateHint.IsEnabled = true;
            return;
        }

        MapperUpdateButton.IsEnabled = false;
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(updateLifetime.Token);
            timeout.CancelAfter(TimeSpan.FromMinutes(2));
            var installed = await MapperUpdates.InstallAsync(offer, timeout.Token);
            if (closed) return;
            if (!TryPersist())
                throw new IOException("Mapper settings could not be saved.");
            MapperUpdates.Launch(installed, waitForCurrent: true);
            Close();
        }
        catch (Exception ex) when (IsUpdateError(ex))
        {
            if (!closed)
                MessageBox.Show(this,
                    Ui("Das Update konnte nicht gestartet werden. Deine bisherige Version funktioniert weiterhin. Prüfe die Internetverbindung oder lade das Update manuell von GitHub.",
                       "The update could not be started. Your existing Mapper still works. Check your connection or download the update manually from GitHub."),
                    Ui("Mapper-Update", "Mapper update"), MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally { if (!closed) MapperUpdateButton.IsEnabled = MapperUpdateHint.IsEnabled = true; }
    }

    private async Task CheckMapperUpdateAsync(bool explicitCheck)
    {
        MapperUpdateButton.IsEnabled = false;
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(updateLifetime.Token);
            timeout.CancelAfter(TimeSpan.FromSeconds(25));
            mapperOffer = await MapperUpdates.CheckAsync(timeout.Token);
            if (!closed && explicitCheck && mapperOffer == null)
                MessageBox.Show(this, Ui("Kein neueres freigegebenes Update verfügbar.", "No newer approved update is available."),
                    "Mapper", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) when (IsUpdateError(ex))
        {
            if (!closed && explicitCheck)
                MessageBox.Show(this, Ui("Die Updatesuche war gerade nicht möglich.", "Could not check for updates right now."),
                    "Mapper", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        finally
        {
            if (!closed)
            {
                MapperUpdateButton.IsEnabled = true;
                UpdateMapperUpdateButton();
            }
        }
        if (closed || mapperOffer is not { } found) return;
        if (explicitCheck)
        {
            await OfferMapperUpdateAsync(found);
            return;
        }
        var now = DateTimeOffset.UtcNow;
        if (IsActive && MapperUpdates.ShouldRemind(found.Version, settings.LastMapperUpdateReminderVersion,
            settings.LastMapperUpdateReminderUtc, now))
        {
            settings.LastMapperUpdateReminderVersion = found.Version.ToString(3);
            settings.LastMapperUpdateReminderUtc = now;
            if (TryPersist()) await OfferMapperUpdateAsync(found);
        }
    }

    private static bool IsUpdateError(Exception error) => error is IOException or InvalidDataException or UnauthorizedAccessException or
        HttpRequestException or JsonException or OperationCanceledException or System.ComponentModel.Win32Exception or
        InvalidOperationException or NotSupportedException;
}
