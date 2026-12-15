<script setup lang="ts">
import Dialog from 'primevue/dialog'

withDefaults(
  defineProps<{
    visible: boolean
    title: string
    variant?: 'dialog' | 'sheet'
    closable?: boolean
    closeOnEscape?: boolean
  }>(),
  {
    variant: 'dialog',
    closable: true,
    closeOnEscape: true,
  },
)

const emitir = defineEmits<{
  'update:visible': [boolean]
  show: []
  hide: []
}>()
</script>

<template>
  <Dialog
    :visible="visible"
    modal
    :header="title"
    :position="variant === 'sheet' ? 'bottom' : 'center'"
    :closable="closable"
    :close-on-escape="closeOnEscape"
    :class="variant === 'sheet' ? 'dialogo-sheet' : 'dialogo-agenda'"
    @update:visible="valor => emitir('update:visible', valor)"
    @show="emitir('show')"
    @hide="emitir('hide')"
  >
    <slot />
  </Dialog>
</template>
