import { NextResponse, type NextRequest } from "next/server";
import { apiBaseUrl, SESSION_COOKIE } from "@/lib/session";

/**
 * Runs on the server before every request.
 * - /api/v1/* is forwarded to the C# API with the token from the httpOnly cookie as a Bearer header.
 * - Every page except /login and /register needs a session; without one, the user goes to /login.
 */
export function proxy(request: NextRequest) {
  const token = request.cookies.get(SESSION_COOKIE)?.value;
  const { pathname, search } = request.nextUrl;

  if (pathname.startsWith("/api/v1/")) {
    const headers = new Headers(request.headers);
    headers.delete("cookie"); // the API never needs the browser's cookies
    if (token) headers.set("authorization", `Bearer ${token}`);
    return NextResponse.rewrite(new URL(`${apiBaseUrl}${pathname}${search}`), { request: { headers } });
  }

  const isAuthPage = pathname === "/login" || pathname === "/register";
  if (!token && !isAuthPage) return NextResponse.redirect(new URL("/login", request.url));
  if (token && isAuthPage) return NextResponse.redirect(new URL("/", request.url));
  return NextResponse.next();
}

export const config = {
  // Everything except Next's own files and the /auth/* routes, which handle the cookie themselves.
  matcher: ["/((?!_next/|favicon.ico|auth/).*)"],
};