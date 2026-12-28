export const WEATHERS = ['Sunny', 'Cloudy', 'Rainy', 'Windy', 'Hot', 'Cold'];

export function weatherIcon(weather: string) {
  const match = WEATHERS.find((w) => w.toLowerCase() === weather.trim().toLowerCase());
  return `assets/icons.svg#${match ? 'i-w-' + match.toLowerCase() : 'i-weather'}`;
}
