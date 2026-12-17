import { NextResponse } from "next/server";
import { apiBaseUrl, SESSION_COOKIE } from "./session";

type TokenBody = { accessToken?: string; expiresAtUtc?: string; title?: string } | null;

/**
 * Sends the email and password to the API. On success, stores the token in an httpOnly,
 * SameSite=Lax cookie (Secure in production) and returns only { ok: true } to the browser.
 */
export async function forwardToAuthApi(request: Request, path: "login" | "register") {
  const apiResponse = await fetch(`${apiBaseUrl}/api/v1/auth/${path}`, {
    method: "POST",
    headers: { "content-type": "application/json" },
    body: await request.text(),
    cache: "no-store",
  });
  const data = (await apiResponse.json().catch(() => null)) as TokenBody;

  if (!apiResponse.ok || !data?.accessToken || !data.expiresAtUtc) {
    return NextResponse.json(
      { title: data?.title ?? "Something went wrong. Please try again." },
      { status: apiResponse.ok ? 500 : apiResponse.status },
    );
  }

  const response = NextResponse.json({ ok: true });
  response.cookies.set(SESSION_COOKIE, data.accessToken, {
    httpOnly: true,
    secure: process.env.NODE_ENV === "production",
    sameSite: "lax",
    path: "/",
    expires: new Date(data.expiresAtUtc),
  });
  return response;
}