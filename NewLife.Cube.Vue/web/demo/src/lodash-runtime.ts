export function forIn<T extends object>(object: T, iteratee: (value: unknown, key: string, object: T) => void) {
  for (const key of Object.keys(object ?? {})) iteratee(object[key as keyof T], key, object);
  return object;
}

export default { forIn };
