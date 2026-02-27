using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace RealEstateAgents.Compliance;

/// <summary>
/// Engine for enforcing investment and operational constraints.
/// </summary>
public class ConstraintsEngine
{
    private readonly ILogger _logger;
    private readonly List<Constraint> _constraints;

    public ConstraintsEngine(ILogger<ConstraintsEngine> logger)
    {
        _logger = logger;
        _constraints = LoadDefaultConstraints();
    }

    /// <summary>
    /// Validate a value against all constraints.
    /// </summary>
    public ConstraintValidationResult Validate(string constraintId, object value)
    {
        var constraint = _constraints.FirstOrDefault(c => c.Id == constraintId);
        if (constraint == null)
        {
            return new ConstraintValidationResult
            {
                IsValid = true,
                Message = $"No constraint found with ID: {constraintId}"
            };
        }

        return ValidateConstraint(constraint, value);
    }

    /// <summary>
    /// Validate all constraints against a context.
    /// </summary>
    public List<ConstraintValidationResult> ValidateAll(ConstraintContext context)
    {
        var results = new List<ConstraintValidationResult>();

        foreach (var constraint in _constraints)
        {
            var value = GetContextValue(context, constraint.Category);
            var result = ValidateConstraint(constraint, value);

            if (!result.IsValid)
            {
                _logger.LogWarning(
                    "Constraint {ConstraintId} violated: {Message}",
                    constraint.Id, result.Message);
            }

            results.Add(result);
        }

        return results;
    }

    /// <summary>
    /// Add a custom constraint.
    /// </summary>
    public void AddConstraint(Constraint constraint)
    {
        _constraints.Add(constraint);
        _logger.LogInformation("Added constraint: {Id}", constraint.Id);
    }

    /// <summary>
    /// Remove a constraint.
    /// </summary>
    public void RemoveConstraint(string constraintId)
    {
        var removed = _constraints.RemoveAll(c => c.Id == constraintId);
        if (removed > 0)
        {
            _logger.LogInformation("Removed constraint: {Id}", constraintId);
        }
    }

    private ConstraintValidationResult ValidateConstraint(Constraint constraint, object? value)
    {
        if (value == null)
        {
            return new ConstraintValidationResult
            {
                IsValid = true,
                ConstraintId = constraint.Id,
                Message = "No value to validate"
            };
        }

        var result = constraint.Type switch
        {
            ConstraintType.MaxValue => ValidateMaxValue(constraint, value),
            ConstraintType.MinValue => ValidateMinValue(constraint, value),
            ConstraintType.Pattern => ValidatePattern(constraint, value),
            ConstraintType.Required => ValidateRequired(constraint, value),
            ConstraintType.Forbidden => ValidateForbidden(constraint, value),
            _ => new ConstraintValidationResult { IsValid = true }
        };

        result.ConstraintId = constraint.Id;
        return result;
    }

    private ConstraintValidationResult ValidateMaxValue(Constraint constraint, object value)
    {
        if (value is decimal decimalValue && constraint.MaxValue.HasValue)
        {
            if (decimalValue > constraint.MaxValue.Value)
            {
                return new ConstraintValidationResult
                {
                    IsValid = false,
                    Message = $"Value {decimalValue} exceeds maximum {constraint.MaxValue}"
                };
            }
        }
        else if (value is int intValue && constraint.MaxValue.HasValue)
        {
            if (intValue > constraint.MaxValue.Value)
            {
                return new ConstraintValidationResult
                {
                    IsValid = false,
                    Message = $"Value {intValue} exceeds maximum {constraint.MaxValue}"
                };
            }
        }

        return new ConstraintValidationResult { IsValid = true };
    }

    private ConstraintValidationResult ValidateMinValue(Constraint constraint, object value)
    {
        if (value is decimal decimalValue && constraint.MinValue.HasValue)
        {
            if (decimalValue < constraint.MinValue.Value)
            {
                return new ConstraintValidationResult
                {
                    IsValid = false,
                    Message = $"Value {decimalValue} is below minimum {constraint.MinValue}"
                };
            }
        }
        else if (value is int intValue && constraint.MinValue.HasValue)
        {
            if (intValue < constraint.MinValue.Value)
            {
                return new ConstraintValidationResult
                {
                    IsValid = false,
                    Message = $"Value {intValue} is below minimum {constraint.MinValue}"
                };
            }
        }

        return new ConstraintValidationResult { IsValid = true };
    }

    private ConstraintValidationResult ValidatePattern(Constraint constraint, object value)
    {
        if (string.IsNullOrEmpty(constraint.Pattern) || value is not string stringValue)
        {
            return new ConstraintValidationResult { IsValid = true };
        }

        if (!Regex.IsMatch(stringValue, constraint.Pattern))
        {
            return new ConstraintValidationResult
            {
                IsValid = false,
                Message = $"Value does not match required pattern"
            };
        }

        return new ConstraintValidationResult { IsValid = true };
    }

    private ConstraintValidationResult ValidateRequired(Constraint constraint, object value)
    {
        if (value == null || (value is string s && string.IsNullOrEmpty(s)))
        {
            return new ConstraintValidationResult
            {
                IsValid = false,
                Message = "Required value is missing"
            };
        }

        return new ConstraintValidationResult { IsValid = true };
    }

    private ConstraintValidationResult ValidateForbidden(Constraint constraint, object value)
    {
        if (value is string stringValue && constraint.ForbiddenValues?.Length > 0)
        {
            foreach (var forbidden in constraint.ForbiddenValues)
            {
                if (stringValue.ToLower().Contains(forbidden.ToLower()))
                {
                    return new ConstraintValidationResult
                    {
                        IsValid = false,
                        Message = $"Value contains forbidden content: {forbidden}"
                    };
                }
            }
        }

        return new ConstraintValidationResult { IsValid = true };
    }

    private object? GetContextValue(ConstraintContext context, ConstraintCategory category)
    {
        return category switch
        {
            ConstraintCategory.Financial => context.Price,
            ConstraintCategory.Compliance => context.OutputText,
            ConstraintCategory.Operational => context.Status,
            _ => null
        };
    }

    private List<Constraint> LoadDefaultConstraints()
    {
        return new List<Constraint>
        {
            // Financial constraints
            new()
            {
                Id = "F1",
                Category = ConstraintCategory.Financial,
                Type = ConstraintType.MaxValue,
                Description = "Never recommend properties above $300,000",
                MaxValue = 300000
            },
            new()
            {
                Id = "F2",
                Category = ConstraintCategory.Financial,
                Type = ConstraintType.MinValue,
                Description = "Never recommend if projected cash flow is negative",
                MinValue = 0
            },
            new()
            {
                Id = "F3",
                Category = ConstraintCategory.Financial,
                Type = ConstraintType.MinValue,
                Description = "Always require minimum 1.25 DSCR",
                MinValue = 1.25m
            },

            // Compliance constraints
            new()
            {
                Id = "C1",
                Category = ConstraintCategory.Compliance,
                Type = ConstraintType.Forbidden,
                Description = "Never use discriminatory language",
                ForbiddenValues = new[] { "good for families", "safe neighborhood", "young professionals" }
            },

            // Operational constraints
            new()
            {
                Id = "O1",
                Category = ConstraintCategory.Operational,
                Type = ConstraintType.Required,
                Description = "Never make offers without human approval"
            }
        };
    }
}

public class Constraint
{
    public string Id { get; set; } = "";
    public ConstraintCategory Category { get; set; }
    public ConstraintType Type { get; set; }
    public string Description { get; set; } = "";
    public decimal? MinValue { get; set; }
    public decimal? MaxValue { get; set; }
    public string? Pattern { get; set; }
    public string[]? ForbiddenValues { get; set; }
}

public enum ConstraintCategory
{
    Financial,
    Compliance,
    Operational
}

public enum ConstraintType
{
    MaxValue,
    MinValue,
    Pattern,
    Required,
    Forbidden
}

public class ConstraintContext
{
    public decimal? Price { get; set; }
    public string? OutputText { get; set; }
    public string? Status { get; set; }
}

public class ConstraintValidationResult
{
    public bool IsValid { get; set; }
    public string ConstraintId { get; set; } = "";
    public string Message { get; set; } = "";
}
