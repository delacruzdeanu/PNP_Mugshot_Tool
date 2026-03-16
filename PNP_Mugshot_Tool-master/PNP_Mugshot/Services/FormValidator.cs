using System.Collections.Generic;
using PNP_Mugshot.Models;

namespace PNP_Mugshot.Services
{
    public class ValidationError
    {
        public string FieldName { get; }
        public string Message { get; }

        public ValidationError(string fieldName, string message)
        {
            FieldName = fieldName;
            Message = message;
        }
    }

    public static class FormValidator
    {
        public static List<ValidationError> Validate(PersonInfo person)
        {
            var errors = new List<ValidationError>();
            if (person == null)
            {
                errors.Add(new ValidationError("LastName", "Person information is required."));
                return errors;
            }

            RequireField(errors, person.LastName, "LastName", "Last Name is required.");
            RequireField(errors, person.FirstName, "FirstName", "First Name is required.");
            RequireField(errors, person.PnpControlNumber, "PnpControlNumber", "PNP Control Number is required.");
            RequireField(errors, person.Sex, "Sex", "Sex is required.");
            RequireField(errors, person.Address, "Address", "Address is required.");

            if (!person.DateOfBirth.HasValue)
                errors.Add(new ValidationError("DateOfBirth", "Date of Birth is required."));

            return errors;
        }

        private static void RequireField(List<ValidationError> errors, string value,
            string fieldName, string message)
        {
            if (string.IsNullOrWhiteSpace(value))
                errors.Add(new ValidationError(fieldName, message));
        }
    }
}
