import { computed, signal, Signal } from '@angular/core';

export interface SearchOption {
  id: number;
  label: string;
}

/** Holds combobox search, open state, active option index, and keyboard handling. */
export function createSearchSelect(
  options: Signal<SearchOption[]>,
  onChange?: (selected: SearchOption | null, value: string) => void,
) {
  const query = signal('');
  const open = signal(false);
  const active = signal(-1);

  const matches = computed(() => {
    const term = query().trim().toLowerCase();
    const list = options();
    // A chosen name still lists everyone.
    const chosen = list.some((option) => option.label.toLowerCase() === term);
    return chosen ? list : list.filter((option) => option.label.toLowerCase().includes(term));
  });

  const type = (value: string) => {
    query.set(value);
    open.set(true);
    active.set(-1);
    const match = options().find((option) => option.label === value) ?? null;
    onChange?.(match, value);
  };

  const choose = (option: SearchOption) => {
    query.set(option.label);
    open.set(false);
    active.set(-1);
    onChange?.(option, option.label);
  };

  const clear = () => {
    query.set('');
    open.set(false);
    active.set(-1);
    onChange?.(null, '');
  };

  const onKey = (event: KeyboardEvent) => {
    const list = matches();
    if (event.key === 'Escape' && open()) {
      event.preventDefault();
      open.set(false);
    } else if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
      event.preventDefault();
      open.set(true);
      const step = event.key === 'ArrowDown' ? 1 : -1;
      if (list.length) active.set((active() + step + list.length) % list.length);
    } else if (event.key === 'Enter' && open() && list[active()]) {
      event.preventDefault();
      choose(list[active()]);
    }
  };

  return { query, open, active, matches, type, choose, clear, onKey };
}
