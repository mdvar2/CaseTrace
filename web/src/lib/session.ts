/** Name of the httpOnly cookie that holds the API access token. JavaScript in the browser can never read it. */
export const SESSION_COOKIE = "ct_session";

/** Where the C# API lives. Local default matches `dotnet run`; set API_BASE_URL when deployed. */
export const apiBaseUrl = process.env.API_BASE_URL ?? "http://localhost:5196";