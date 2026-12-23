import { notFound } from "next/navigation";
import { NextRequest, NextResponse } from "next/server";
import { getServerSession } from "next-auth";
import { createDownloadVerification } from "@/actions/downloadVerification";

export async function GET(
  req: NextRequest,
  context: { params: Promise<{ id: string }> }
) {
  const { id } = await context.params;

  const session = await getServerSession();
  if (!session?.user?.email) {
    return NextResponse.redirect(new URL("/login", req.url));
  }

  // The API only issues a verification to someone who bought the product
  let verificationId: string;
  try {
    verificationId = await createDownloadVerification(id);
  } catch {
    return NextResponse.json(
      { error: "You have not purchased this product" },
      { status: 403 }
    );
  }

  const res = await fetch(
    `${process.env.API_URL}/api/downloads/${encodeURIComponent(verificationId)}`,
    {
      headers: {
        "X-Internal-Key": process.env.INTERNAL_API_KEY!,
      },
      cache: "no-store",
    }
  );

  if (res.status === 404) return notFound();

  if (!res.ok) {
    return NextResponse.json(
      { error: "Failed to download file" },
      { status: res.status }
    );
  }

  const headers = new Headers();
  const contentType = res.headers.get("content-type");
  const contentDisposition = res.headers.get("content-disposition");
  const contentLength = res.headers.get("content-length");

  if (contentType) headers.set("Content-Type", contentType);
  if (contentDisposition) headers.set("Content-Disposition", contentDisposition);
  if (contentLength) headers.set("Content-Length", contentLength);

  return new NextResponse(res.body, {
    status: 200,
    headers,
  });
}