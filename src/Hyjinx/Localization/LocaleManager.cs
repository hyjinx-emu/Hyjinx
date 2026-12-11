using Hyjinx.Ava.Emulation;
using Hyjinx.Ava.UI.ViewModels;
using Hyjinx.Common;
using Hyjinx.HLE.Utilities;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace Hyjinx.Ava.Localization;

internal class LocaleManager : BaseModel
{
    /// <summary>
    /// Defines the default language code.
    /// </summary>
    private const string DefaultLanguageCode = "en_US";

    private readonly Dictionary<LocaleKeys, string> _localeStrings;
    private readonly ConcurrentDictionary<LocaleKeys, object[]> _dynamicValues;

    public static LocaleManager Instance { get; } = new();
    public event Action LocaleChanged;

    public LocaleManager()
    {
        _localeStrings = new Dictionary<LocaleKeys, string>();
        _dynamicValues = new ConcurrentDictionary<LocaleKeys, object[]>();

        LoadLanguage(DefaultLanguageCode);
    }

    public string this[LocaleKeys key]
    {
        get
        {
            // Check if the locale contains the key.
            if (_localeStrings.TryGetValue(key, out string? value))
            {
                // Check if the localized string needs to be formatted.
                if (_dynamicValues.TryGetValue(key, out var dynamicValue))
                {
                    try
                    {
                        return string.Format(value, dynamicValue);
                    }
                    catch (Exception)
                    {
                        // If formatting the default text failed return the key.
                        return key.ToString();
                    }
                }

                return value;
            }

            // If the locale text doesn't exist return the key.
            return key.ToString();
        }
        set
        {
            _localeStrings[key] = value;

            OnPropertyChanged();
        }
    }

    public bool IsRTL()
    {
        return CurrentLanguage switch
        {
            "ar_SA" or "he_IL" => true,
            _ => false
        };
    }

    public string UpdateAndGetDynamicValue(LocaleKeys key, params object[] values)
    {
        _dynamicValues[key] = values;

        OnPropertyChanged("Item");

        return this[key];
    }

    /// <summary>
    /// Gets the current language.
    /// </summary>
    public string CurrentLanguage { get; private set; }

    public void LoadLanguage(string languageCode)
    {
        var locale = LoadJsonLanguage(languageCode);
        if (locale == null)
        {
            throw new NotSupportedException($"The language code '{languageCode}' is not supported.");
        }

        CurrentLanguage = languageCode;

        foreach (var item in locale)
        {
            _localeStrings[item.Key] = item.Value;
        }

        OnPropertyChanged("Item");
        LocaleChanged?.Invoke();
    }

    private static Dictionary<LocaleKeys, string>? LoadJsonLanguage(string languageCode)
    {
        var localeStrings = new Dictionary<LocaleKeys, string>();

        string languageJson = EmbeddedResources.ReadAllText($"Hyjinx/Ava/Assets/Locales/{languageCode}.json");
        if (languageJson == null)
        {
            // We were unable to find file for that language code.
            return null;
        }

        var strings = JsonHelper.Deserialize(languageJson, CommonJsonContext.Default.StringDictionary);

        foreach (var item in strings)
        {
            if (Enum.TryParse<LocaleKeys>(item.Key, out var key))
            {
                localeStrings[key] = item.Value;
            }
        }

        return localeStrings;
    }
}