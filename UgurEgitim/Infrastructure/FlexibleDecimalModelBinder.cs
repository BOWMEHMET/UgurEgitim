using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.Globalization;

namespace UgurEgitim.Infrastructure
{
    // Türkçe bölgesel ayarlarda tarayıcıdan gelen "450.50" ile "450,50" değerlerinin
    // ikisini de hatasız ayrıştırır (para birimi gösterimi tr-TR olarak kalır).
    public class FlexibleDecimalModelBinder : IModelBinder
    {
        public Task BindModelAsync(ModelBindingContext bindingContext)
        {
            var modelName = bindingContext.ModelName;
            var valueProviderResult = bindingContext.ValueProvider.GetValue(modelName);
            if (valueProviderResult == ValueProviderResult.None)
            {
                return Task.CompletedTask;
            }

            bindingContext.ModelState.SetModelValue(modelName, valueProviderResult);
            var raw = valueProviderResult.FirstValue?.Trim();

            if (string.IsNullOrEmpty(raw))
            {
                if (bindingContext.ModelMetadata.IsNullableValueType)
                {
                    bindingContext.Result = ModelBindingResult.Success(null);
                }
                return Task.CompletedTask;
            }

            var cleaned = raw.Replace(" ", "").Replace("₺", "");

            // Hem nokta hem virgül varsa sonuncusunu ondalık ayırıcı kabul et
            if (cleaned.Contains('.') && cleaned.Contains(','))
            {
                if (cleaned.LastIndexOf(',') > cleaned.LastIndexOf('.'))
                {
                    cleaned = cleaned.Replace(".", "").Replace(',', '.');
                }
                else
                {
                    cleaned = cleaned.Replace(",", "");
                }
            }
            else if (cleaned.Contains(','))
            {
                cleaned = cleaned.Replace(',', '.');
            }

            if (decimal.TryParse(cleaned, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed))
            {
                bindingContext.Result = ModelBindingResult.Success(parsed);
            }
            else
            {
                bindingContext.ModelState.TryAddModelError(modelName, "Lütfen geçerli bir sayısal fiyat değeri giriniz.");
            }

            return Task.CompletedTask;
        }
    }

    public class FlexibleDecimalModelBinderProvider : IModelBinderProvider
    {
        public IModelBinder? GetBinder(ModelBinderProviderContext context)
        {
            var modelType = context.Metadata.ModelType;
            if (modelType == typeof(decimal) || modelType == typeof(decimal?))
            {
                return new FlexibleDecimalModelBinder();
            }

            return null;
        }
    }
}
