import { CampusMeetupSpots } from "@/components/catalog/CampusMeetupSpots";
import { FeaturedCarousel } from "@/components/catalog/FeaturedCarousel";
import { Hero } from "@/components/catalog/Hero";
import { HowItWorks } from "@/components/catalog/HowItWorks";
import { PricingSection } from "@/components/catalog/PricingSection";
import { SavingsComparison } from "@/components/catalog/SavingsComparison";
import { SellerBanner } from "@/components/catalog/SellerBanner";
import { SellerStories } from "@/components/catalog/SellerStories";
import { TrustAndFaq } from "@/components/catalog/TrustAndFaq";
import { Footer } from "@/components/layout/Footer";
import { WaveDivider } from "@/components/ui/WaveDivider";

export default function HomePage() {
  return (
    <>
      <main>
        <Hero />
        <WaveDivider from="surface" to="mint" variant="a" />

        <FeaturedCarousel />
        <WaveDivider from="mint" to="surface" variant="b" />

        <SavingsComparison />
        <WaveDivider from="surface" to="crimson" variant="c" />

        <HowItWorks />
        <WaveDivider from="crimson" to="mint" variant="a" />

        <CampusMeetupSpots />
        <WaveDivider from="mint" to="surface" variant="b" />

        <TrustAndFaq />
        <WaveDivider from="surface" to="mint" variant="c" />

        <SellerStories />
        <WaveDivider from="mint" to="crimson" variant="a" />

        <PricingSection />
        <WaveDivider from="crimson" to="mint" variant="b" />

        <SellerBanner />
        <WaveDivider from="mint" to="crimson" variant="c" />
      </main>
      <Footer />
    </>
  );
}
