import createClient from "openapi-fetch";
import type { components, paths } from "./schema";

// Typed client generated from openapi/v1.json. Relative URLs: Next forwards /api/v1 to the C# API.
export const api = createClient<paths>({ baseUrl: "" });

// If the session has expired or is missing, the API answers 401: send the user to sign in again.
api.use({
  onResponse({ response }) {
    // A full page load (not router.push) so every cached query from the old session is dropped.
    // eslint-disable-next-line @next/next/no-location-assign-relative-destination
    if (response.status === 401 && typeof window !== "undefined") window.location.href = "/login";
    return response;
  },
});

export type Schemas = components["schemas"];

/** Turns a problem+json error into an Error whose message is the problem title. */
export function problem(error: unknown): Error {
  const title =
    typeof error === "object" && error !== null && "title" in error
      ? String((error as { title: unknown }).title)
      : "Something went wrong. Please try again.";
  return new Error(title);
}