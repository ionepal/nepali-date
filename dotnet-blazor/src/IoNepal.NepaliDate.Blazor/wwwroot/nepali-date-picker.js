// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// Optional helper of the Blazor pickers (loaded on demand with IJSRuntime). Without it everything still works;
// it only stops the page from scrolling on calendar keys and keeps the popup on screen.

const DAY_KEYS = new Set(['ArrowLeft', 'ArrowRight', 'ArrowUp', 'ArrowDown', 'PageUp', 'PageDown', 'Home', 'End', 'Enter', ' ', 'Spacebar']);
const LIST_KEYS = new Set(['ArrowLeft', 'ArrowRight', 'ArrowUp', 'ArrowDown', 'PageUp', 'PageDown', 'Home', 'End']);

/** Prevents the browser's default action (scrolling) for the calendar keys handled by Blazor. */
export function init(calendar) {
  if (!calendar || calendar.__npInit) return;
  calendar.__npInit = true;
  calendar.addEventListener('keydown', (e) => {
    const t = e.target;
    if (!(t instanceof Element)) return;
    if (t.classList.contains('np-day')) { if (DAY_KEYS.has(e.key)) e.preventDefault(); return; }
    if ((t.classList.contains('np-month') || t.classList.contains('np-year')) && LIST_KEYS.has(e.key)) e.preventDefault();
  });
}

/** Puts the popup below the field, or above it when there is more room there; keeps its left edge on screen. */
export function place(root, popup) {
  if (!root || !popup) return;
  const field = root.querySelector('.np-field') || root;
  const a = field.getBoundingClientRect();
  popup.removeAttribute('data-np-top');
  popup.style.left = '0px';
  const p = popup.getBoundingClientRect();
  const gap = 4;
  const below = window.innerHeight - a.bottom - gap;
  const above = a.top - gap;
  if (!(p.height <= below || below >= above)) popup.setAttribute('data-np-top', '');
  const overflowRight = a.left + p.width - window.innerWidth + 8;
  if (overflowRight > 0) popup.style.left = `${-Math.min(overflowRight, Math.max(0, a.left - 8))}px`;
}
