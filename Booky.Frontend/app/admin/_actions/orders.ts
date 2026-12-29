"use server";

import { adminHeaders, requireAdmin } from "@/lib/adminAuth";

export async function deleteOrder(id: string): Promise<{ deleted: boolean; notFound?: boolean }> {
  await requireAdmin();

  const res = await fetch(
    `${process.env.API_URL}/api/admin/orders/${encodeURIComponent(id)}`,
    {
      method: "DELETE",
      headers: await adminHeaders(),
      cache: "no-store",
    }
  );

  if (res.status === 404) {
    return { deleted: false, notFound: true };
  }

  if (!res.ok) {
    throw new Error(`Failed to delete order: ${res.status}`);
  }

  return { deleted: true };
}