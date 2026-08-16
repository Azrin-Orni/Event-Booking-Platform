export function FormField({
  label,
  children,
}: {
  label: string;
  children: React.ReactNode;
}) {
  return (
    <label className="flex flex-col gap-1.5">
      <span className="text-sm text-dim">{label}</span>
      {children}
    </label>
  );
}

export const inputClass =
  "rounded-card border border-border bg-surface px-3 py-2 text-ink placeholder:text-dim/60 outline-none focus:border-accent";
