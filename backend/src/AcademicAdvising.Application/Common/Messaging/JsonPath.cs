using System.Text.Json;

namespace AcademicAdvising.Application.Common.Messaging;

public static class JsonPath
{
    /// <summary>The field as the client wrote it: <c>Items[0].CourseId</c> becomes <c>items[0].courseId</c>.</summary>
    public static string Of(string propertyPath) =>
        string.Join('.', propertyPath.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName));
}
