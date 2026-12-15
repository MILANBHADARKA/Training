// Module Name: StudentHelper
// Purpose: Provides evaluation utilities for academic marks and grading.
// Description: Contains calculation algorithms to determine student letter grades and examination pass/fail status.
// Author: Milan Bhadarka

namespace CSharpDemo.NamespaceAndLibraries.Utilities;

/// <summary>
/// Provides calculation and evaluation utility methods for academic student data.
/// </summary>
public class StudentHelper
{
    /// <summary>
    /// Computes the corresponding letter grade based on marks obtained out of 100.
    /// </summary>
    /// <remarks>
    /// Called from: NamespaceAndLibraryDemo.Run()
    /// Process Logic:
    /// - Marks >= 90: Returns "A+"
    /// - Marks >= 80: Returns "A"
    /// - Marks >= 70: Returns "B"
    /// - Marks >= 60: Returns "C"
    /// - Otherwise  : Returns "F"
    /// </remarks>
    /// <param name="marks">Numerical marks obtained (0 to 100).</param>
    /// <returns>A string representation of the academic grade (e.g., "A+", "A", "B", "C", "F").</returns>
    public string GetGrade(int marks)
    {
        if (marks >= 90)
        {
            return "A+";
        }
        else if (marks >= 80)
        {
            return "A";
        }
        else if (marks >= 70)
        {
            return "B";
        }
        else if (marks >= 60)
        {
            return "C";
        }
        else
        {
            return "F";
        }
    }

    /// <summary>
    /// Determines whether the student meets the minimum passing score.
    /// </summary>
    /// <remarks>
    /// Called from: NamespaceAndLibraryDemo.Run()
    /// Condition: A score of 40 or higher is required to pass.
    /// </remarks>
    /// <param name="marks">Marks secured by the student.</param>
    /// <returns><c>true</c> if marks are greater than or equal to 40; otherwise, <c>false</c>.</returns>
    public bool IsPassed(int marks)
    {
        return marks >= 40;
    }
}
