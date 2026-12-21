// ionepal Nepali Date Picker: the one stylesheet of the pickers (Web Component shadow root and Angular
// components with ViewEncapsulation.ShadowDom). Every colour and size comes from a --np-* custom property, so
// a page themes the picker from outside; the dark preset only changes the fallbacks.
// angular-picker/src/lib/np-date-picker.css is generated from this file (angular-picker/scripts/sync-shared.mjs).

const LIGHT = `
  --_primary: var(--np-primary, #003893);
  --_on-primary: var(--np-on-primary, #ffffff);
  --_bg: var(--np-bg, #ffffff);
  --_surface: var(--np-surface, #f3f5fa);
  --_text: var(--np-text, #1c2230);
  --_muted: var(--np-muted, #7c8598);
  --_weekend: var(--np-weekend, #c8102e);
  --_disabled: var(--np-disabled, #c4c9d3);
  --_range: var(--np-range, #dce6fb);
  --_today-border: var(--np-today-border, var(--np-primary, #003893));
  --_border: var(--np-border, #dde2ea);
  --_hover: var(--np-hover, rgba(0, 56, 147, 0.08));
  --_focus: var(--np-focus-ring, var(--np-primary, #003893));
  --_shadow: var(--np-shadow, 0 10px 28px rgba(15, 23, 42, 0.16), 0 2px 6px rgba(15, 23, 42, 0.08));
  color-scheme: light;`;

const DARK = `
  --_primary: var(--np-primary, #7ea6ff);
  --_on-primary: var(--np-on-primary, #0b1220);
  --_bg: var(--np-bg, #1b1f27);
  --_surface: var(--np-surface, #252b36);
  --_text: var(--np-text, #e7eaf0);
  --_muted: var(--np-muted, #8d96a8);
  --_weekend: var(--np-weekend, #ff7a8a);
  --_disabled: var(--np-disabled, #4b5262);
  --_range: var(--np-range, #2a3d66);
  --_today-border: var(--np-today-border, var(--np-primary, #7ea6ff));
  --_border: var(--np-border, #363d4a);
  --_hover: var(--np-hover, rgba(126, 166, 255, 0.14));
  --_focus: var(--np-focus-ring, var(--np-primary, #7ea6ff));
  --_shadow: var(--np-shadow, 0 10px 28px rgba(0, 0, 0, 0.55));
  color-scheme: dark;`;

export const PICKER_CSS = `
:host {
  display: inline-block;
  position: relative;
  box-sizing: border-box;
  vertical-align: top;
  font-family: var(--np-font-family, system-ui, -apple-system, "Segoe UI", Roboto, "Noto Sans", "Noto Sans Devanagari", "Nirmala UI", "Mangal", sans-serif);
  font-size: var(--np-font-size, 14px);
  line-height: 1.25;
}
:host([hidden]) { display: none; }
*, *::before, *::after { box-sizing: border-box; }
[hidden] { display: none !important; }

.np-root {${LIGHT}
  --_radius: var(--np-radius, 12px);
  --_cell: var(--np-cell-size, 40px);
  color: var(--_text);
}
.np-root.np-dark {${DARK}
}
@media (prefers-color-scheme: dark) {
  .np-root.np-auto {${DARK}
  }
}

/* field + popup */
.np-field {
  display: flex;
  align-items: stretch;
  min-width: 13em;
  background: var(--_bg);
  border: 1px solid var(--_border);
  border-radius: calc(var(--_radius) * 0.67);
  overflow: hidden;
}
.np-field:focus-within { border-color: var(--_focus); box-shadow: 0 0 0 2px color-mix(in srgb, var(--_focus) 25%, transparent); }
.np-input {
  flex: 1 1 auto;
  min-width: 0;
  border: 0;
  outline: 0;
  background: transparent;
  color: var(--_text);
  font: inherit;
  padding: 0.55em 0.75em;
}
.np-input::placeholder { color: var(--_muted); }
.np-input[aria-invalid="true"] { color: var(--_weekend); }
.np-toggle {
  flex: 0 0 auto;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 2.5em;
  border: 0;
  border-left: 1px solid var(--_border);
  background: var(--_surface);
  color: var(--_primary);
  cursor: pointer;
  padding: 0;
}
.np-toggle svg { width: 1.2em; height: 1.2em; }
.np-toggle:hover { background: var(--_hover); }
.np-root.np-is-disabled .np-field { opacity: 0.55; }
.np-root.np-is-disabled .np-toggle, .np-root.np-is-readonly .np-toggle { cursor: default; }
.np-popup {
  position: absolute;
  z-index: var(--np-z-index, 1000);
  left: 0;
  top: calc(100% + 4px);
}
.np-popup.np-top { top: auto; bottom: calc(100% + 4px); }

/* calendar */
.np-calendar {
  display: inline-block;
  background: var(--_bg);
  color: var(--_text);
  border: 1px solid var(--_border);
  border-radius: var(--_radius);
  box-shadow: var(--_shadow);
  padding: 0.5em;
  user-select: none;
  -webkit-user-select: none;
}
.np-root:not(.np-popup-mode) .np-calendar { box-shadow: var(--np-inline-shadow, none); }
.np-header {
  display: flex;
  align-items: center;
  gap: 0.25em;
  background: var(--_surface);
  border-radius: calc(var(--_radius) * 0.67);
  padding: 0.25em;
  margin-bottom: 0.4em;
}
.np-title {
  flex: 1 1 auto;
  display: flex;
  flex-direction: column;
  align-items: center;
  border: 0;
  background: transparent;
  color: var(--_text);
  font: inherit;
  font-weight: 600;
  font-size: 1.05em;
  padding: 0.3em 0.4em;
  border-radius: calc(var(--_radius) * 0.5);
  cursor: pointer;
}
.np-title:hover { background: var(--_hover); }
.np-title:disabled { cursor: default; background: transparent; }
.np-ad-title { font-size: 0.75em; font-weight: 400; color: var(--_muted); margin-top: 0.1em; }
.np-nav {
  flex: 0 0 auto;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 2.2em;
  height: 2.2em;
  border: 0;
  border-radius: 50%;
  background: transparent;
  color: var(--_text);
  font: inherit;
  font-size: 1.1em;
  cursor: pointer;
}
.np-nav:hover:not(:disabled) { background: var(--_hover); }
.np-nav:disabled { color: var(--_disabled); cursor: default; }
.np-nav svg { width: 1em; height: 1em; }

.np-grid { display: grid; grid-template-columns: repeat(7, var(--_cell)); outline: none; }
.np-row { display: contents; }
.np-weekday {
  height: calc(var(--_cell) * 0.75);
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 0.8em;
  font-weight: 600;
  color: var(--_muted);
}
.np-weekday.np-weekend { color: var(--_weekend); }
.np-day {
  position: relative;
  width: var(--_cell);
  height: var(--_cell);
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  border-radius: 50%;
  color: var(--_text);
  cursor: pointer;
  outline: none;
  font-variant-numeric: tabular-nums;
}
.np-day:hover:not(.np-disabled) { background: var(--_hover); }
.np-day.np-weekend { color: var(--_weekend); }
.np-day.np-other-month { color: var(--_muted); opacity: 0.75; }
.np-day.np-in-range { background: var(--_range); border-radius: 0; }
.np-day.np-in-range.np-range-start { border-radius: 50% 0 0 50%; }
.np-day.np-in-range.np-range-end { border-radius: 0 50% 50% 0; }
.np-day.np-in-range.np-range-start.np-range-end { border-radius: 50%; }
.np-day.np-today { box-shadow: inset 0 0 0 2px var(--_today-border); }
.np-day.np-selected { background: var(--_primary); color: var(--_on-primary); opacity: 1; }
.np-day.np-disabled { color: var(--_disabled); cursor: default; opacity: 1; text-decoration: line-through; text-decoration-color: color-mix(in srgb, var(--_disabled) 60%, transparent); }
.np-day.np-hidden { visibility: hidden; pointer-events: none; }
.np-day:focus-visible, .np-day.np-focused:focus { box-shadow: 0 0 0 2px var(--_bg), 0 0 0 4px var(--_focus); z-index: 1; }
.np-day.np-today:focus-visible, .np-day.np-today.np-focused:focus { box-shadow: inset 0 0 0 2px var(--_today-border), 0 0 0 2px var(--_bg), 0 0 0 4px var(--_focus); }
.np-day-num { font-size: 1em; line-height: 1; }
.np-day-ad { font-size: 0.62em; line-height: 1; color: var(--_muted); margin-top: 0.15em; }
.np-day.np-selected .np-day-ad { color: inherit; opacity: 0.8; }
.np-day-label { font-size: 0.55em; line-height: 1; max-width: 100%; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; margin-top: 0.1em; }
.np-day-dot { position: absolute; bottom: 12%; width: 5px; height: 5px; border-radius: 50%; background: var(--_weekend); }
.np-day.np-has-ad .np-day-dot, .np-day.np-has-label .np-day-dot { bottom: auto; top: 9%; right: 16%; }

.np-month-grid, .np-year-grid {
  display: grid;
  width: calc(var(--_cell) * 7);
  gap: 0.35em;
  padding: 0.25em 0;
}
.np-month-grid { grid-template-columns: repeat(3, 1fr); }
.np-year-grid { grid-template-columns: repeat(4, 1fr); }
.np-month, .np-year {
  border: 0;
  border-radius: calc(var(--_radius) * 0.67);
  background: transparent;
  color: var(--_text);
  font: inherit;
  padding: 0.75em 0.25em;
  cursor: pointer;
}
.np-year { padding: 0.6em 0.25em; }
.np-month:hover:not(:disabled), .np-year:hover:not(:disabled) { background: var(--_hover); }
.np-month.np-current, .np-year.np-current { box-shadow: inset 0 0 0 1px var(--_border); }
.np-month.np-selected, .np-year.np-selected { background: var(--_primary); color: var(--_on-primary); }
.np-month:disabled, .np-year:disabled { color: var(--_disabled); cursor: default; }
.np-month:focus-visible, .np-year:focus-visible, .np-nav:focus-visible, .np-title:focus-visible, .np-btn:focus-visible, .np-toggle:focus-visible {
  outline: 2px solid var(--_focus);
  outline-offset: 1px;
}

.np-footer {
  display: flex;
  align-items: center;
  gap: 0.4em;
  border-top: 1px solid var(--_border);
  margin-top: 0.4em;
  padding-top: 0.45em;
}
.np-spacer { flex: 1 1 auto; }
.np-btn {
  border: 1px solid var(--_border);
  border-radius: calc(var(--_radius) * 0.5);
  background: transparent;
  color: var(--_primary);
  font: inherit;
  font-size: 0.9em;
  padding: 0.4em 0.8em;
  cursor: pointer;
}
.np-btn:hover:not(:disabled) { background: var(--_hover); }
.np-btn:disabled { color: var(--_disabled); cursor: default; }
.np-btn.np-primary-btn { background: var(--_primary); border-color: var(--_primary); color: var(--_on-primary); }
.np-btn.np-primary-btn:hover { filter: brightness(1.08); background: var(--_primary); }
.np-root.np-is-disabled .np-calendar { opacity: 0.6; pointer-events: none; }
.np-sr { position: absolute; width: 1px; height: 1px; overflow: hidden; clip: rect(0 0 0 0); white-space: nowrap; }
`;

export default PICKER_CSS;
