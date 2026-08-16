document.querySelectorAll('[data-decimal-input]').forEach((input) => {
    input.addEventListener('input', () => {
        const compact = input.value.replace(/[^0-9.,]/g, '');
        const separatorIndex = compact.search(/[.,]/);

        if (separatorIndex === -1) {
            input.value = compact;
            return;
        }

        const integerPart = compact.slice(0, separatorIndex).replace(/\D/g, '') || '0';
        const decimalPart = compact.slice(separatorIndex + 1).replace(/[.,]/g, '').slice(0, 2);
        input.value = `${integerPart},${decimalPart}`;
    });
});
