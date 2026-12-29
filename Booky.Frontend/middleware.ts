import { NextRequest, NextResponse } from "next/server";
import { isRateLimited } from "./lib/rateLimit";
import { ADMIN_COOKIE, isAdmin } from "./lib/adminAuth";

export async function middleware(req: NextRequest) {
  const { pathname } = req.nextUrl;

  // The admin area uses the browser's built-in login
  if (pathname === "/admin" || pathname.startsWith("/admin/")) {
    // Valid admin token in the cookie: continue to the page
    if (await isAdmin(req.cookies.get(ADMIN_COOKIE)?.value)) return;

    // Otherwise: go to the login page
    return NextResponse.redirect(new URL("/admin-login", req.url));
  }

  // Only submissions are limited (logins, sign-ups, password resets, orders), not page views
  if (req.method === "POST") {
    const ip =
      req.headers.get("x-forwarded-for")?.split(",")[0]?.trim() || "127.0.0.1";

    if (await isRateLimited(ip)) {
      return NextResponse.json(
        { error: "Too many requests. Please try again later." },
        { status: 429, headers: { "Retry-After": "60" } }
      );
    }
  }
}

export const config = {
  matcher: [
    "/admin",
    "/admin/:path*",
    "/admin-login",
    "/login",
    "/signup",
    "/requestpasswordreset",
    "/passwordreset",
    "/orders",
    "/api/auth/callback/:path*",
    "/api/orders/:path*",
  ],
};
