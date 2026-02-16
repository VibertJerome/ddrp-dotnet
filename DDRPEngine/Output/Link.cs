/// <summary>
/// HateOAS hyperlink
/// </summary>
/// <param name="Href">URL</param>
/// <param name="Rel">Relative URL</param>
/// <param name="Method">Method: GET, POST, UPDATE, etc.</param>
/// <param name="MimeTypes">MIME types of the data returned by the method</param>
/// <param name="Title">Title</param>
public record struct Link(string Href, string Rel, string Method, IEnumerable<string>? MimeTypes, string Title);