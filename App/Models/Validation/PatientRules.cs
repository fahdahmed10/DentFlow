namespace App.Models.Validation;

/// <summary>
/// The text-format rules for patient fields, written once and used by BOTH the Register form
/// (PatientCreateViewModel) and the Edit form (PatientEditViewModel), so they can never disagree.
///
/// The patterns avoid \p{L} on purpose: the browser's jQuery validation builds a JavaScript RegExp
/// without the Unicode flag, where \p{L} would not work. Explicit \u ranges behave the same in
/// C# and in JavaScript, so client-side and server-side validation give the same answer.
/// </summary>
public static class PatientRules
{
    // Letters only: Latin (with accents) and Arabic letters. Digits (0-9 and Arabic-Indic digits)
    // and symbols such as @#$ are rejected. Words may be separated by one space, apostrophe,
    // hyphen or dot, so "Mary-Ann", "O'Brien" and "Abu Bakr" are fine, "  " or "Ali--" are not.
    public const string NamePattern =
        @"^[A-Za-z\u00C0-\u00D6\u00D8-\u00F6\u00F8-\u00FF\u0621-\u0652]+([ '.\-][A-Za-z\u00C0-\u00D6\u00D8-\u00F6\u00F8-\u00FF\u0621-\u0652]+)*$";

    public const string NameMessage =
        "{0} can contain only letters (spaces, apostrophes and hyphens between words are allowed).";

    // Digits only, with an optional leading "+": 10 to 15 digits (international maximum is 15).
    // To require a fixed length, for example 11 digits, change {10,15} to {11}.
    public const string PhonePattern = @"^\+?[0-9]{10,15}$";

    public const string PhoneMessage =
        "Phone number must be 10 to 15 digits (numbers only, optional leading +).";

    // name@domain.tld : the domain part must contain a dot and end in a 2+ letter extension,
    // so "test@gmail" is rejected while "test@gmail.com" is accepted.
    public const string EmailPattern =
        @"^[A-Za-z0-9._%+\-]+@[A-Za-z0-9\-]+(\.[A-Za-z0-9\-]+)*\.[A-Za-z]{2,}$";

    public const string EmailMessage =
        "Please enter a valid email address, for example name@example.com.";
}