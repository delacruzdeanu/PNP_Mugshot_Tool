using System;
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

            RequireAllowedValue(errors, person.Sex, "Sex", Constants.FieldOptions.Sex, "Sex must be Male or Female.");
            RequireAllowedValue(errors, person.BloodType, "BloodType", Constants.FieldOptions.BloodTypes, "Blood Type must be a valid option.");

            RequireMaxLength(errors, person.PnpControlNumber, "PnpControlNumber", Constants.FieldLimits.CodeField, "PNP Control Number is too long.");
            RequireMaxLength(errors, person.LastName, "LastName", Constants.FieldLimits.NameField, "Last Name is too long.");
            RequireMaxLength(errors, person.FirstName, "FirstName", Constants.FieldLimits.NameField, "First Name is too long.");
            RequireMaxLength(errors, person.MiddleName, "MiddleName", Constants.FieldLimits.NameField, "Middle Name is too long.");
            RequireMaxLength(errors, person.NickName, "NickName", Constants.FieldLimits.NameField, "Nick Name is too long.");
            RequireMaxLength(errors, person.BarCodeNr, "BarCodeNr", Constants.FieldLimits.CodeField, "Bar Code Nr is too long.");
            RequireMaxLength(errors, person.Address, "Address", Constants.FieldLimits.AddressField, "Address is too long.");
            RequireMaxLength(errors, person.PlaceOfBirth, "PlaceOfBirth", Constants.FieldLimits.GeneralField, "Place of Birth is too long.");
            RequireMaxLength(errors, person.Citizenship, "Citizenship", Constants.FieldLimits.GeneralField, "Citizenship is too long.");
            RequireMaxLength(errors, person.Occupation, "Occupation", Constants.FieldLimits.GeneralField, "Occupation is too long.");
            RequireMaxLength(errors, person.Fpc, "Fpc", Constants.FieldLimits.CodeField, "FPC is too long.");
            RequireMaxLength(errors, person.Build, "Build", Constants.FieldLimits.GeneralField, "Build is too long.");
            RequireMaxLength(errors, person.Ref, "Ref", Constants.FieldLimits.CodeField, "REF is too long.");
            RequireMaxLength(errors, person.PoliceStation, "PoliceStation", Constants.FieldLimits.GeneralField, "Police Station is too long.");
            RequireMaxLength(errors, person.ArrestNr, "ArrestNr", Constants.FieldLimits.CodeField, "Arrest Nr. is too long.");
            RequireMaxLength(errors, person.BarcodeNumber, "BarcodeNumber", Constants.FieldLimits.CodeField, "Barcode Number is too long.");

            return errors;
        }

        private static void RequireField(List<ValidationError> errors, string value,
            string fieldName, string message)
        {
            if (string.IsNullOrWhiteSpace(value))
                errors.Add(new ValidationError(fieldName, message));
        }

        private static void RequireAllowedValue(List<ValidationError> errors, string value,
            string fieldName, string[] allowedValues, string message)
        {
            if (string.IsNullOrWhiteSpace(value)) return;

            bool isAllowed = Array.Exists(allowedValues,
                allowed => string.Equals(allowed, value.Trim(), StringComparison.OrdinalIgnoreCase));

            if (!isAllowed)
                errors.Add(new ValidationError(fieldName, message));
        }

        private static void RequireMaxLength(List<ValidationError> errors, string value,
            string fieldName, int maxLength, string message)
        {
            if (!string.IsNullOrEmpty(value) && value.Length > maxLength)
                errors.Add(new ValidationError(fieldName, message));
        }
    }
}
