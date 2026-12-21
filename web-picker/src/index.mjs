// @ionepal/nepali-date-picker: importing this module registers <nepali-date-picker>.
// The framework-free core (also used by @ionepal/ngx-nepali-date-picker) is at '@ionepal/nepali-date-picker/core'.
import { NepaliDatePickerElement, defineNepaliDatePicker } from './nepali-date-picker.mjs';

defineNepaliDatePicker();

export { NepaliDatePickerElement, defineNepaliDatePicker };
export * from './core.mjs';
export { PICKER_CSS } from './styles.mjs';
