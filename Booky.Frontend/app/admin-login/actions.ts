"use server";

import { cookies } from "next/headers";
import { redirect } from "next/navigation";
import { ADMIN_COOKIE } from "@/lib/adminAuth";

export async function adminLogin(
  _previous: string | null,
  formData: FormData
): Promise<string | null> {
  const res = await fetch(`${process.env.API_URL}/api/admin/verify-login`, {
    method: "POST",
    headers: {
      "Content-Type": "application/json",
      "X-Internal-Key": process.env.INTERNAL_API_KEY!,
    },
    body: JSON.stringify({
      email: String(formData.get("email") ?? ""),
      password: String(formData.get("password") ?? ""),
    }),
    cache: "no-store",
  });

  if (res.status === 429) return "Too many attempts. Try again in a few minutes.";
  if (res.status === 401) return "Wrong email or password";
  if (!res.ok) return "Could not log in. Try again later.";

  const login = await res.json();
  if (login.mustChangePassword)
    return "Change your temporary password in the warehouse app first.";

  (await cookies()).set(ADMIN_COOKIE, login.token, {
    httpOnly: true, // JavaScript in the browser can't read it
    secure: process.env.NODE_ENV === "production",
    sameSite: "strict", // not sent from other sites
    path: "/admin", // only sent to the admin area
    maxAge: 12 * 60 * 60, // same as the token
  });

  redirect("/admin");
}