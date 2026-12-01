import Image from "next/image";
import preloader from "@/assets/preloader.gif";

/** Spinner with a message, shown while server data is still loading. */
export function LoadingStatus({ label }: { label: string }) {
  return (
    <div role="status" className="flex flex-col items-center justify-center gap-3 py-16">
      <Image src={preloader} alt="" unoptimized priority className="h-16 w-auto" />
      <p className="text-sm text-cei-gray">{label}</p>
    </div>
  );
}
