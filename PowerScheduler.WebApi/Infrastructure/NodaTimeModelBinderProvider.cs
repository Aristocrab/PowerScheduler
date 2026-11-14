using Microsoft.AspNetCore.Mvc.ModelBinding;
using NodaTime;
using NodaTime.Text;

namespace PowerScheduler.WebApi.Infrastructure;

public sealed class NodaTimeModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        var type = Nullable.GetUnderlyingType(context.Metadata.ModelType) ?? context.Metadata.ModelType;

        if (type == typeof(Instant))
        {
            return new NodaTimeModelBinder<Instant>(InstantPattern.ExtendedIso);
        }

        if (type == typeof(LocalDate))
        {
            return new NodaTimeModelBinder<LocalDate>(LocalDatePattern.Iso);
        }

        if (type == typeof(LocalTime))
        {
            return new NodaTimeModelBinder<LocalTime>(LocalTimePattern.ExtendedIso);
        }

        if (type == typeof(Duration))
        {
            return new NodaTimeModelBinder<Duration>(DurationPattern.Roundtrip);
        }

        return null;
    }
}

public sealed class NodaTimeModelBinder<T> : IModelBinder
{
    private readonly IPattern<T> _pattern;

    public NodaTimeModelBinder(IPattern<T> pattern)
    {
        _pattern = pattern;
    }

    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var valueResult = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);
        if (valueResult == ValueProviderResult.None)
        {
            return Task.CompletedTask;
        }

        bindingContext.ModelState.SetModelValue(bindingContext.ModelName, valueResult);

        var text = valueResult.FirstValue;
        if (string.IsNullOrEmpty(text))
        {
            return Task.CompletedTask;
        }

        var parsed = _pattern.Parse(text);
        if (parsed.Success)
        {
            bindingContext.Result = ModelBindingResult.Success(parsed.Value);
        }
        else
        {
            bindingContext.ModelState.TryAddModelError(
                bindingContext.ModelName,
                $"'{text}' is not a valid {typeof(T).Name} value.");
        }

        return Task.CompletedTask;
    }
}
