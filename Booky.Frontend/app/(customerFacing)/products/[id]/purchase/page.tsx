import { notFound, redirect } from "next/navigation";
import { getServerSession } from "next-auth";
import Stripe from "stripe";
import { CheckoutForm } from "./_components/CheckoutForm";
import { fetchProductById } from "@/lib/products";

const stripe = new Stripe(process.env.STRIPE_SECRET_KEY as string);

export default async function PurchasePage({
  params,
}: {
  params: Promise<{ id: string }>;
}) {
  const { id } = await params;

  // An order belongs to an account, so log in before paying
  const session = await getServerSession();
  const email = session?.user?.email;
  if (!email) redirect("/login");

  const product = await fetchProductById(id);

  if (!product) return notFound();

  if (!product.isAvailableForPurchase) {
    return notFound();
  }

  const paymentIntent = await stripe.paymentIntents.create({
    amount: product.priceInCents,
    currency: "USD",
    metadata: { productId: product.id, email },
  });

  if (paymentIntent.client_secret == null) {
    throw new Error(
      "Stripe failed to create payment intent in PurchasePage"
    );
  }

  return (
    <CheckoutForm
      product={product}
      customerEmail={email}
      clientSecret={paymentIntent.client_secret}
    />
  );
}