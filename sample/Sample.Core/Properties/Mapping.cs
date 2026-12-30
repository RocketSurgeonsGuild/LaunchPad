using Riok.Mapperly.Abstractions;

[assembly:
    MapperDefaults(
        EnumMappingIgnoreCase = true,
        EnabledConversions = MappingConversionType.All ^ MappingConversionType.ImplicitCast ^ MappingConversionType.ExplicitCast
    )]
