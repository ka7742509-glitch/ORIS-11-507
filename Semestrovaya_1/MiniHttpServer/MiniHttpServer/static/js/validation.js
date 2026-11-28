(function () {
    const rules = {
        name: {
            pattern: /^[A-Za-z0-9\u00C0-\u024F\s\-',.]{3,100}$/,
            message: 'Название: 3-100 символов, буквы (включая акцентированные), цифры, пробелы и дефисы.'
        },
        manaCost: {
            pattern: /^([0-9XWUBRGCwubrgc\s]|One (white|blue|black|red|green|colorless) mana|One (white|blue|black|red|green) or (white|blue|black|red|green) hybrid mana){1,100}$/,
            message: 'Мана: цифры, символы WUBRGC или текстовая мана.'
        },
        login: {
            pattern: /^[a-zA-Z0-9_]{3,20}$/,
            message: 'Логин: 3-20 символов, латиница, цифры, подчёркивание.'
        }
    };

    document.querySelectorAll('form').forEach(function (form) {
        form.querySelectorAll('input[name], textarea[name]').forEach(function (field) {
            const rule = rules[field.name];

            const error = document.createElement('span');
            error.className = 'field-error';
            error.hidden = true;
            field.insertAdjacentElement('afterend', error);

            function check() {
                let message = '';
                if (field.required && field.value.trim().length === 0) {
                    message = 'Обязательное поле.';
                } else if (rule && field.value.length > 0 && !rule.pattern.test(field.value)) {
                    message = rule.message;
                }
                error.textContent = message;
                error.hidden = message.length === 0;
                field.classList.toggle('input--invalid', message.length > 0);
                return message.length === 0;
            }

            field.addEventListener('input', check);
            field.addEventListener('blur', check);
            field._check = check;

            const max = parseInt(field.getAttribute('maxlength') || '0', 10);
            if (max > 0) {
                const counter = document.createElement('span');
                counter.className = 'field-counter';
                field.insertAdjacentElement('afterend', counter);
                const update = function () {
                    counter.textContent = field.value.length + ' / ' + max;
                };
                field.addEventListener('input', update);
                update();
            }
        });

        form.addEventListener('submit', function (e) {
            let ok = true;
            form.querySelectorAll('input[name], textarea[name]').forEach(function (f) {
                if (f._check && !f._check()) ok = false;
            });
            if (!ok) e.preventDefault();
        });
    });
})();