import Image, {type StaticImageData} from "next/image";
import {AiGeneratedLabel} from "@/features/marketing/components/ai-generated-label";
import type {Locale} from "@/i18n/config";

export function MarketingVisual({
    src,
    locale,
    division,
    priority = false,
    sizes = "(min-width: 1024px) 42vw, 100vw",
}: {
    src: StaticImageData;
    locale: Locale;
    division: "express" | "digital";
    priority?: boolean;
    sizes?: string;
}) {
    return (
        <div className="relative">
            <Image
                alt=""
                className="block h-auto w-full object-contain"
                priority={priority}
                sizes={sizes}
                src={src}
            />
            <AiGeneratedLabel division={division} locale={locale}/>
        </div>
    );
}
