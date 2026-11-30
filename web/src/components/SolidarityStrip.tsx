/**
 * A thin strip in the blue and yellow of the flag of Ukraine along the top of the page: decoration
 * and solidarity, so it says nothing to a screen reader. Its colours are the two tokens `theme.css`
 * keeps for it and nothing else on the page uses them.
 */
export function SolidarityStrip() {
  return (
    <div aria-hidden="true" className="w-full">
      <div className="h-1 bg-ua-blue" />
      <div className="h-1 bg-ua-yellow" />
    </div>
  );
}
