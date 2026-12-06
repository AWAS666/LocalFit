using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalFit.Lib.DataBase;
using System;
using System.Threading.Tasks;

namespace LocalFit.ViewModels;

public partial class AddWeightDialogViewModel : DialogViewModel<WeightTracker>
{
    [ObservableProperty]
    private decimal? weight = 70;

    [ObservableProperty]
    private decimal? height = 175;

    [ObservableProperty]
    private DateTimeOffset birthDate = DateTimeOffset.UtcNow.AddYears(-30);

    [ObservableProperty]
    private string? note;

    private readonly int? entryId;

    public AddWeightDialogViewModel()
    {
        LoadLatestWeight();
    }

    public AddWeightDialogViewModel(WeightTracker entry)
    {
        entryId = entry.Id;
        Weight = entry.Weight;
        Height = entry.Height;
        Note = entry.Note;
        if (entry.BirthDate != DateOnly.MinValue)
        {
            BirthDate = new DateTimeOffset(entry.BirthDate.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        }
    }

    private void LoadLatestWeight()
    {
        using var db = new UserContext();
        var latest = db.GetLatestWeight();
        if (latest != null)
        {
            Weight = latest.Weight;
            Height = latest.Height;
            if (latest.BirthDate != DateOnly.MinValue)
            {
                BirthDate = new DateTimeOffset(latest.BirthDate.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            }
        }
    }

    private bool CanSave()
    {
        return Weight.HasValue && Height.HasValue;
    }

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task Save()
    {
        using var db = new UserContext();
        WeightTracker entry;
        if (entryId is int id)
        {
            var existing = await db.Weight.FindAsync(id);
            if (existing == null)
            {
                Cancel();
                return;
            }

            existing.Weight = Weight!.Value;
            existing.Height = Height!.Value;
            existing.BirthDate = DateOnly.FromDateTime(BirthDate.DateTime);
            existing.Note = Note;
            existing.Updated = DateTime.UtcNow;
            entry = existing;
        }
        else
        {
            entry = new WeightTracker
            {
                Weight = Weight!.Value,
                Height = Height!.Value,
                BirthDate = DateOnly.FromDateTime(BirthDate.DateTime),
                Note = Note
            };
            db.Weight.Add(entry);
        }

        await db.SaveChangesAsync();
        InvokeSaved(entry);
    }

    partial void OnWeightChanged(decimal? value)
    {
        SaveCommand.NotifyCanExecuteChanged();
    }

    partial void OnHeightChanged(decimal? value)
    {
        SaveCommand.NotifyCanExecuteChanged();
    }
}
