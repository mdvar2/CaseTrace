import createClient from "openapi-fetch";
import type { components, paths } from "./schema";

// Typed client generated from openapi/v1.json. Relative URLs: Next forwards /api/v1 to the C# API.
export const api = createClient<paths>({ baseUrl: "" });

export type Schemas = components["schemas"];

/** Turns a problem+json error into an Error whose message is the problem title. */
export function problem(error: unknown): Error {
  const title =
    typeof error === "object" && error !== null && "title" in error
      ? String((error as { title: unknown }).title)
      : "Something went wrong. Please try again.";
  return new Error(title);
}
