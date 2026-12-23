type QueryValue = string | number | boolean | null | undefined | Array<string | number | boolean>;

function stringify(params: Record<string, QueryValue>): string {
  const query = new URLSearchParams();
  for (const [key, value] of Object.entries(params ?? {})) {
    if (value == null) continue;
    if (Array.isArray(value)) {
      for (const item of value) query.append(key, String(item));
      continue;
    }
    query.append(key, String(value));
  }
  return query.toString();
}

export default { stringify };
export { stringify };
