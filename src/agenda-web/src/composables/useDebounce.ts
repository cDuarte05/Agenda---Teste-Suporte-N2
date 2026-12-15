import { getCurrentScope, onScopeDispose, ref, watch, type Ref } from 'vue'

export function useDebounce<T>(fonte: Ref<T>, atrasoMs = 250): Ref<T> {
  const debounced = ref(fonte.value) as Ref<T>
  let timer: ReturnType<typeof setTimeout> | undefined

  watch(fonte, valor => {
    if (timer) clearTimeout(timer)
    timer = setTimeout(() => {
      debounced.value = valor
    }, atrasoMs)
  })

  if (getCurrentScope()) {
    onScopeDispose(() => {
      if (timer) clearTimeout(timer)
    })
  }

  return debounced
}
