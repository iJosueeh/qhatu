import type { Metadata } from "next";
import { cookies } from "next/headers";
import { Inter, Space_Grotesk } from "next/font/google";
import { BottomNav } from "@/components/layout/BottomNav";
import { IntroPreloader } from "@/components/layout/IntroPreloader";
import { Navbar } from "@/components/layout/Navbar";
import { QhatuSyncBootstrap } from "@/components/layout/QhatuSyncBootstrap";
import { serverApiFetch } from "@/lib/api/server";
import type { CurrentUserResponse } from "@/lib/api/types";
import "./globals.css";

const inter = Inter({
  subsets: ["latin"],
  variable: "--font-inter",
  display: "swap",
});

const spaceGrotesk = Space_Grotesk({
  subsets: ["latin"],
  weight: ["600", "700"],
  variable: "--font-space-grotesk",
  display: "swap",
});

export const metadata: Metadata = {
  title: {
    default: "Qhatu — El marketplace hiperlocal de tu campus",
    template: "%s | Qhatu",
  },
  description:
    "Compra y vende entre clases en tu universidad sin pagar envío. Reserva en un punto seguro del campus y paga al recibir.",
};

export default async function RootLayout({
  children,
}: Readonly<{
  children: React.ReactNode;
}>) {
  const cookieStore = await cookies();
  const isAuthenticated = cookieStore.has("qhatu_refresh");
  const me = isAuthenticated
    ? await serverApiFetch<CurrentUserResponse>("/auth/me", { cache: "no-store" })
    : null;

  return (
    <html
      lang="es"
      suppressHydrationWarning
      className={`${inter.variable} ${spaceGrotesk.variable}`}
    >
      <body className="min-h-screen bg-[var(--bg-canvas)] text-[var(--text-primary)] antialiased">
        <script
          dangerouslySetInnerHTML={{
            __html:
              "try{var t=localStorage.getItem('qhatu_theme');if(t==='dark'||(!t&&window.matchMedia('(prefers-color-scheme: dark)').matches)){document.documentElement.dataset.theme='dark';}if(!sessionStorage.getItem('qhatu_intro_seen')&&!window.matchMedia('(prefers-reduced-motion: reduce)').matches){document.documentElement.dataset.qhatuIntro='pending';}}catch{}",
          }}
        />
        <IntroPreloader />
        <QhatuSyncBootstrap isAuthenticated={isAuthenticated} />
        <Navbar
          isAuthenticated={isAuthenticated}
          userName={me?.fullName ?? null}
          userEmail={me?.institutionalEmail ?? null}
        />
        <div className="min-h-[calc(100vh-64px)] pb-24 md:pb-0">{children}</div>
        <BottomNav />
      </body>
    </html>
  );
}
