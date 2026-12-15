namespace CalendarApp.Tests.Application;

using System.ComponentModel.DataAnnotations;
using CalendarApp.Application.Validation;
using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Enums;

public class DateAfterAttributeTests
{
    private static readonly DateTime Start = new(2026, 12, 10, 10, 0, 0);

    private static EventCreateViewModel ValidModel() => new()
    {
        Title = "Lecture",
        StartDate = Start,
        EndDate = Start.AddHours(2),
        CalendarId = 1
    };

    private static List<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    [Fact]
    public void EndAfterStart_IsValid()
    {
        Assert.Empty(Validate(ValidModel()));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-30)]
    public void EndNotAfterStart_IsInvalid_WithEnglishMessageAndMemberName(int minutesAfterStart)
    {
        var model = ValidModel();
        model.EndDate = Start.AddMinutes(minutesAfterStart);

        var error = Assert.Single(Validate(model));

        Assert.Equal("End must be later than Start.", error.ErrorMessage);
        Assert.Equal([nameof(EventCreateViewModel.EndDate)], error.MemberNames);
    }

    [Fact]
    public void NullValue_IsValid()
    {
        var model = ValidModel();
        model.Recurrence = RecurrenceType.Weekly;
        model.RecurrenceEndDate = null;

        Assert.Empty(Validate(model));
    }

    [Fact]
    public void RecurrenceEndBeforeStart_UsesCustomErrorMessage()
    {
        var model = ValidModel();
        model.Recurrence = RecurrenceType.Daily;
        model.RecurrenceEndDate = Start.AddDays(-1);

        var error = Assert.Single(Validate(model));

        Assert.Equal("The recurrence end must be after the start of the event.", error.ErrorMessage);
        Assert.Equal([nameof(EventCreateViewModel.RecurrenceEndDate)], error.MemberNames);
    }

    [Fact]
    public void WorksOnInheritedProperties()
    {
        var model = new EventEditViewModel { Id = 5, Title = "X", CalendarId = 1, StartDate = Start, EndDate = Start };

        var error = Assert.Single(Validate(model));
        Assert.Contains(nameof(EventEditViewModel.EndDate), error.MemberNames);
    }

    [Fact]
    public void UnknownComparisonProperty_Throws()
    {
        var model = new BrokenModel { End = Start };
        Assert.Throws<InvalidOperationException>(() => Validate(model));
    }

    private sealed class BrokenModel
    {
        [DateAfter("DoesNotExist")]
        public DateTime End { get; set; }
    }
}
