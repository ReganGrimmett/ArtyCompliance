using System.Text.Json;
using Arty.Application.Definitions;

namespace Arty.Api.Tests;

public sealed class SharedDefinitionSchemaEngineTests
{
    [Fact]
    public void Valid_schema_is_accepted()
    {
        var schema =
            CreateSchema();

        var result =
            SharedDefinitionSchemaValidator
                .Validate(schema);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Duplicate_field_keys_are_rejected()
    {
        var first =
            CreateTextField(
                key: "system.name");

        var second =
            CreateTextField(
                key: "system.name") with
                {
                    LogicalFieldId =
                        Guid.NewGuid()
                };

        var schema =
            CreateSchema(
                fields:
                    new[]
                    {
                        first,
                        second
                    });

        var result =
            SharedDefinitionSchemaValidator
                .Validate(schema);

        Assert.Contains(
            result.Errors,
            x =>
                x.Code ==
                "field.key.duplicate");
    }

    [Fact]
    public void Duplicate_logical_field_ids_are_rejected()
    {
        var logicalFieldId =
            Guid.NewGuid();

        var first =
            CreateTextField(
                key: "system.name") with
                {
                    LogicalFieldId =
                        logicalFieldId
                };

        var second =
            CreateTextField(
                key: "system.description") with
                {
                    LogicalFieldId =
                        logicalFieldId
                };

        var schema =
            CreateSchema(
                fields:
                    new[]
                    {
                        first,
                        second
                    });

        var result =
            SharedDefinitionSchemaValidator
                .Validate(schema);

        Assert.Contains(
            result.Errors,
            x =>
                x.Code ==
                "field.logical_id.duplicate");
    }

    [Fact]
    public void Unsupported_field_type_is_rejected()
    {
        var field =
            CreateTextField(
                key: "system.name") with
                {
                    DataType =
                        "unknown_type"
                };

        var result =
            SharedDefinitionSchemaValidator
                .Validate(
                    CreateSchema(
                        fields:
                            new[]
                            {
                                field
                            }));

        Assert.Contains(
            result.Errors,
            x =>
                x.Code ==
                "field.data_type.invalid");
    }

    [Fact]
    public void Select_field_requires_options()
    {
        var field =
            CreateTextField(
                key: "status") with
                {
                    DataType =
                        FieldDataTypes
                            .SingleSelect,
                    Options = null
                };

        var result =
            SharedDefinitionSchemaValidator
                .Validate(
                    CreateSchema(
                        fields:
                            new[]
                            {
                                field
                            }));

        Assert.Contains(
            result.Errors,
            x =>
                x.Code ==
                "field.options.required");
    }

    [Fact]
    public void Sensitive_field_cannot_be_searchable()
    {
        var field =
            CreateTextField(
                key: "secret.value") with
                {
                    IsSensitive = true,
                    IsSearchable = true
                };

        var result =
            SharedDefinitionSchemaValidator
                .Validate(
                    CreateSchema(
                        fields:
                            new[]
                            {
                                field
                            }));

        Assert.Contains(
            result.Errors,
            x =>
                x.Code ==
                "field.sensitive.searchable");
    }

    [Fact]
    public void Valid_custom_field_values_are_accepted()
    {
        var schema =
            CreateSchema();

        var values =
            ParseValues(
                """
                {
                  "system.name": "Production enclave",
                  "status": "active",
                  "risk.score": 7
                }
                """);

        var result =
            CustomFieldValueValidator
                .Validate(
                    schema,
                    values);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Missing_required_value_is_rejected()
    {
        var schema =
            CreateSchema();

        var values =
            ParseValues(
                """
                {
                  "status": "active",
                  "risk.score": 7
                }
                """);

        var result =
            CustomFieldValueValidator
                .Validate(
                    schema,
                    values);

        Assert.Contains(
            result.Errors,
            x =>
                x.Code ==
                "value.required");
    }

    [Fact]
    public void Unknown_custom_field_is_rejected()
    {
        var schema =
            CreateSchema();

        var values =
            ParseValues(
                """
                {
                  "system.name": "Production enclave",
                  "status": "active",
                  "risk.score": 7,
                  "unknown.field": true
                }
                """);

        var result =
            CustomFieldValueValidator
                .Validate(
                    schema,
                    values);

        Assert.Contains(
            result.Errors,
            x =>
                x.Code ==
                "value.field.unknown");
    }

    [Fact]
    public void Incorrect_value_type_is_rejected()
    {
        var schema =
            CreateSchema();

        var values =
            ParseValues(
                """
                {
                  "system.name": "Production enclave",
                  "status": "active",
                  "risk.score": "high"
                }
                """);

        var result =
            CustomFieldValueValidator
                .Validate(
                    schema,
                    values);

        Assert.Contains(
            result.Errors,
            x =>
                x.Code ==
                "value.type.invalid");
    }

    [Fact]
    public void Invalid_select_option_is_rejected()
    {
        var schema =
            CreateSchema();

        var values =
            ParseValues(
                """
                {
                  "system.name": "Production enclave",
                  "status": "deleted",
                  "risk.score": 7
                }
                """);

        var result =
            CustomFieldValueValidator
                .Validate(
                    schema,
                    values);

        Assert.Contains(
            result.Errors,
            x =>
                x.Code ==
                "value.option.invalid");
    }

    [Fact]
    public void Length_and_pattern_constraints_are_enforced()
    {
        var field =
            CreateTextField(
                key: "control.identifier") with
                {
                    IsRequired = true,
                    MinLength = 3,
                    MaxLength = 8,
                    Pattern =
                        "^[A-Z]{2}-[0-9]+$"
                };

        var schema =
            CreateSchema(
                fields:
                    new[]
                    {
                        field
                    });

        var values =
            ParseValues(
                """
                {
                  "control.identifier": "bad"
                }
                """);

        var result =
            CustomFieldValueValidator
                .Validate(
                    schema,
                    values);

        Assert.Contains(
            result.Errors,
            x =>
                x.Code ==
                "value.pattern.mismatch");
    }

    [Fact]
    public void Schema_version_must_increase()
    {
        var previous =
            CreateSchema(
                versionNumber: 2);

        var next =
            CreateSchema(
                versionNumber: 2);

        var result =
            SchemaEvolutionValidator
                .Validate(
                    previous,
                    next);

        Assert.Contains(
            result.Errors,
            x =>
                x.Code ==
                "schema.version.not_incremented");
    }

    [Fact]
    public void Published_logical_field_cannot_disappear()
    {
        var previous =
            CreateSchema();

        var next =
            CreateSchema(
                versionNumber: 2,
                fields:
                    previous.Fields
                        .Where(
                            x =>
                                x.Key !=
                                "risk.score")
                        .ToArray());

        var result =
            SchemaEvolutionValidator
                .Validate(
                    previous,
                    next);

        Assert.Contains(
            result.Errors,
            x =>
                x.Code ==
                "field.removed");
    }

    [Fact]
    public void Logical_field_data_type_cannot_change()
    {
        var previous =
            CreateSchema();

        var nextFields =
            previous.Fields
                .Select(
                    field =>
                        field.Key ==
                            "risk.score"
                            ? field with
                            {
                                DataType =
                                    FieldDataTypes.Text,
                                Minimum = null,
                                Maximum = null
                            }
                            : field)
                .ToArray();

        var next =
            CreateSchema(
                versionNumber: 2,
                fields: nextFields);

        var result =
            SchemaEvolutionValidator
                .Validate(
                    previous,
                    next);

        Assert.Contains(
            result.Errors,
            x =>
                x.Code ==
                "field.data_type.changed");
    }

    [Fact]
    public void Sensitive_field_cannot_be_downgraded()
    {
        var sensitiveField =
            CreateTextField(
                key: "security.secret") with
                {
                    IsSensitive = true
                };

        var previous =
            CreateSchema(
                fields:
                    new[]
                    {
                        sensitiveField
                    });

        var next =
            CreateSchema(
                versionNumber: 2,
                fields:
                    new[]
                    {
                        sensitiveField with
                        {
                            IsSensitive = false
                        }
                    });

        var result =
            SchemaEvolutionValidator
                .Validate(
                    previous,
                    next);

        Assert.Contains(
            result.Errors,
            x =>
                x.Code ==
                "field.sensitivity.downgrade");
    }

    [Fact]
    public void Schema_fingerprint_is_stable_and_content_sensitive()
    {
        var schema =
            CreateSchema();

        var first =
            SchemaFingerprint.Compute(
                schema);

        var second =
            SchemaFingerprint.Compute(
                schema);

        var changed =
            SchemaFingerprint.Compute(
                schema with
                {
                    VersionNumber = 2
                });

        Assert.Equal(
            first,
            second);

        Assert.NotEqual(
            first,
            changed);

        Assert.Equal(
            64,
            first.Length);
    }

    private static SharedDefinitionSchema
        CreateSchema(
            int versionNumber = 1,
            IReadOnlyList<SharedFieldDefinition>?
                fields = null)
    {
        fields ??=
            new SharedFieldDefinition[]
            {
                CreateTextField(
                    key: "system.name") with
                    {
                        IsRequired = true,
                        IsSearchable = true,
                        MinLength = 1,
                        MaxLength = 200
                    },

                CreateTextField(
                    key: "status") with
                    {
                        DataType =
                            FieldDataTypes
                                .SingleSelect,
                        Options =
                            new[]
                            {
                                new SharedFieldOption(
                                    "active",
                                    "Active",
                                    0),

                                new SharedFieldOption(
                                    "inactive",
                                    "Inactive",
                                    1)
                            }
                    },

                CreateTextField(
                    key: "risk.score") with
                    {
                        DataType =
                            FieldDataTypes.Integer,
                        Minimum = 0,
                        Maximum = 10
                    }
            };

        return
            new SharedDefinitionSchema(
                TargetType:
                    "compliance.record",
                VersionNumber:
                    versionNumber,
                Fields:
                    fields);
    }

    private static SharedFieldDefinition
        CreateTextField(
            string key)
    {
        return
            new SharedFieldDefinition(
                LogicalFieldId:
                    Guid.NewGuid(),
                Key:
                    key,
                Label:
                    key,
                DataType:
                    FieldDataTypes.Text);
    }

    private static
        IReadOnlyDictionary<string, JsonElement>
        ParseValues(
            string json)
    {
        using var document =
            JsonDocument.Parse(json);

        return
            document.RootElement
                .EnumerateObject()
                .ToDictionary(
                    x => x.Name,
                    x => x.Value.Clone(),
                    StringComparer.Ordinal);
    }
}