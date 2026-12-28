/**
 * 未保存修改确认框的界面文案。
 *
 * 独立于后端字段词表，覆盖全部受支持语言；供表单页、单对象页与列表表单弹层共用。
 */
export const FORM_LEAVE_MESSAGES: Record<string, Record<string, string>> = {
  'zh-CN': {
    'formLeave.title': '有未保存的修改',
    'formLeave.message': '离开后修改的内容将丢失，确定离开吗？',
    'formLeave.keepEditing': '继续编辑',
    'formLeave.discard': '放弃修改',
  },
  'zh-TW': {
    'formLeave.title': '有未儲存的修改',
    'formLeave.message': '離開後修改的內容將遺失，確定離開嗎？',
    'formLeave.keepEditing': '繼續編輯',
    'formLeave.discard': '放棄修改',
  },
  'en-US': {
    'formLeave.title': 'Unsaved changes',
    'formLeave.message': 'Unsaved changes will be lost. Leave anyway?',
    'formLeave.keepEditing': 'Keep editing',
    'formLeave.discard': 'Discard changes',
  },
  'es-ES': {
    'formLeave.title': 'Cambios sin guardar',
    'formLeave.message': 'Los cambios sin guardar se perderán. ¿Salir de todos modos?',
    'formLeave.keepEditing': 'Seguir editando',
    'formLeave.discard': 'Descartar cambios',
  },
  'de-DE': {
    'formLeave.title': 'Nicht gespeicherte Änderungen',
    'formLeave.message': 'Nicht gespeicherte Änderungen gehen verloren. Trotzdem verlassen?',
    'formLeave.keepEditing': 'Weiter bearbeiten',
    'formLeave.discard': 'Änderungen verwerfen',
  },
  'ja-JP': {
    'formLeave.title': '未保存の変更があります',
    'formLeave.message': '保存していない変更は失われます。離れますか？',
    'formLeave.keepEditing': '編集を続ける',
    'formLeave.discard': '変更を破棄',
  },
  'fr-FR': {
    'formLeave.title': 'Modifications non enregistrées',
    'formLeave.message': 'Les modifications non enregistrées seront perdues. Quitter ?',
    'formLeave.keepEditing': "Continuer l'édition",
    'formLeave.discard': 'Abandonner les modifications',
  },
  'pt-BR': {
    'formLeave.title': 'Alterações não salvas',
    'formLeave.message': 'As alterações não salvas serão perdidas. Sair mesmo assim?',
    'formLeave.keepEditing': 'Continuar editando',
    'formLeave.discard': 'Descartar alterações',
  },
  'ru-RU': {
    'formLeave.title': 'Несохранённые изменения',
    'formLeave.message': 'Несохранённые изменения будут потеряны. Выйти?',
    'formLeave.keepEditing': 'Продолжить редактирование',
    'formLeave.discard': 'Отменить изменения',
  },
  'ko-KR': {
    'formLeave.title': '저장하지 않은 변경 사항 있음',
    'formLeave.message': '저장하지 않은 변경 사항이 사라집니다. 나갈까요?',
    'formLeave.keepEditing': '계속 편집',
    'formLeave.discard': '변경 사항 버리기',
  },
  'ar-SA': {
    'formLeave.title': 'تغييرات غير محفوظة',
    'formLeave.message': 'ستُفقد التغييرات غير المحفوظة. هل تريد المغادرة؟',
    'formLeave.keepEditing': 'متابعة التحرير',
    'formLeave.discard': 'تجاهل التغييرات',
  },
};
