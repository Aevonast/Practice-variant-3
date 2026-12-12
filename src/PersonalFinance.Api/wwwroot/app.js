import { createApp, computed, nextTick, onUnmounted, ref, watch } from "./vendor/vue.esm-browser.prod.js";
import { api } from "./api.js";

const navigation = [
    { key: "overview", label: "Обзор", icon: "◫" },
    { key: "transactions", label: "Транзакции", icon: "≋" },
    { key: "categories", label: "Категории", icon: "▦" },
    { key: "items", label: "Статьи расходов", icon: "≡" }
];

const resources = {
    category: { path: "categories", add: "Новая категория", edit: "Редактировать категорию", remove: "Удалить категорию?" },
    item: { path: "expense-items", add: "Новая статья", edit: "Редактировать статью", remove: "Удалить статью?" },
    transaction: { path: "transactions", add: "Новый расход", edit: "Редактировать расход", remove: "Удалить расход?" }
};

const badgeLabels = {
    green: "Экономный день",
    yellow: "Обычные траты",
    red: "Затратный день"
};

const budgetColors = [
    "#1b806c",
    "#3b68ab",
    "#7e57a8",
    "#667927",
    "#347f96",
    "#965478"
];

const currency = new Intl.NumberFormat("ru-RU", {
    style: "currency",
    currency: "RUB",
    maximumFractionDigits: 2,
    trailingZeroDisplay: "stripIfInteger"
});
const shortDate = new Intl.DateTimeFormat("ru-RU", { day: "numeric", month: "short", year: "numeric" });
const displayDate = value => shortDate.format(new Date(value + "T00:00:00"));
const cash = value => currency.format(value);

function currentPage() {
    const key = window.location.hash.slice(1);
    return navigation.some(entry => entry.key === key) ? key : "overview";
}

const TransactionTable = {
    template: "#transaction-table",
    props: { entries: { type: Array, required: true }, editable: Boolean },
    emits: ["edit", "remove"],
    setup() {
        return { displayDate, cash };
    }
};

createApp({
    components: { TransactionTable },
    setup() {
        const today = new Date().toLocaleDateString("sv-SE");
        const page = ref(currentPage());
        const day = ref(today);
        const month = ref(today.slice(0, 7));
        const filter = ref("all");
        const budgets = ref([]);
        const categories = ref([]);
        const items = ref([]);
        const entries = ref([]);
        const daily = ref(null);
        const loading = ref(true);
        const loadError = ref("");
        const form = ref(null);
        const dialog = ref(null);
        const saving = ref(false);
        const formError = ref("");
        const references = ref([]);
        const loadingReferences = ref(false);
        let pageRequest;
        let referenceRequest;

        const onHashChange = () => { page.value = currentPage(); };
        window.addEventListener("hashchange", onHashChange);
        onUnmounted(() => {
            window.removeEventListener("hashchange", onHashChange);
            pageRequest?.abort();
            referenceRequest?.abort();
        });

        const pageTitle = computed(() => navigation.find(entry => entry.key === page.value).label);
        const recent = computed(() => entries.value.slice(0, 6));
        const totals = computed(() => ({
            spent: entries.value.reduce((sum, entry) => sum + entry.amount, 0),
            budget: budgets.value.reduce((sum, category) => sum + category.monthlyBudget, 0),
            remaining: budgets.value.reduce((sum, category) => sum + category.remaining, 0)
        }));

        const originalArticle = computed(() => {
            const transaction = form.value?.row;
            if (form.value?.kind !== "transaction" || !transaction) {
                return null;
            }

            return references.value.find(item => item.id === transaction.expenseItemId) ?? {
                id: transaction.expenseItemId,
                name: transaction.expenseItemName,
                categoryName: transaction.categoryName,
                isActive: transaction.expenseItemIsActive
            };
        });
        const articleLocked = computed(() => originalArticle.value?.isActive === false);
        const availableArticles = computed(() => articleLocked.value
            ? [originalArticle.value]
            : references.value.filter(item => item.isActive));
        const dialogTitle = computed(() => {
            if (!form.value) {
                return "";
            }

            const resource = resources[form.value.kind];
            if (form.value.remove) {
                return resource.remove;
            }

            return form.value.row ? resource.edit : resource.add;
        });
        const cannotSave = computed(() => {
            if (!form.value || saving.value || loadingReferences.value) {
                return true;
            }

            if (form.value.remove) {
                return false;
            }

            return (form.value.kind === "item" && references.value.length === 0)
                || (form.value.kind === "transaction" && availableArticles.value.length === 0);
        });

        async function reload() {
            pageRequest?.abort();
            const controller = new AbortController();
            pageRequest = controller;
            const get = path => api(path, { signal: controller.signal });
            const monthQuery = "?month=" + encodeURIComponent(month.value || today.slice(0, 7));
            const dayQuery = "?date=" + encodeURIComponent(day.value || today);
            loading.value = true;
            loadError.value = "";

            try {
                if (page.value === "overview") {
                    [budgets.value, entries.value, daily.value] = await Promise.all([
                        get("categories/monthly-summary" + monthQuery),
                        get("transactions" + monthQuery),
                        get("transactions/daily-summary" + dayQuery)
                    ]);
                } else if (page.value === "transactions") {
                    const query = filter.value === "day" ? dayQuery : filter.value === "month" ? monthQuery : "";
                    [entries.value, daily.value] = await Promise.all([
                        get("transactions" + query),
                        filter.value === "day" ? get("transactions/daily-summary" + dayQuery) : null
                    ]);
                } else if (page.value === "categories") {
                    categories.value = await get("categories");
                } else {
                    items.value = await get("expense-items");
                }
            } catch (error) {
                if (!controller.signal.aborted) {
                    loadError.value = error.message;
                }
            } finally {
                if (pageRequest === controller) {
                    loading.value = false;
                }
            }
        }

        watch([page, day, month, filter], reload, { immediate: true });

        function viewDailyTransactions() {
            filter.value = "day";
            window.location.hash = "transactions";
        }

        function progress(category) {
            if (category.monthlyBudget === 0) {
                return category.spent > 0 ? 100 : 0;
            }

            return Math.min(100, 100 * category.spent / category.monthlyBudget);
        }

        async function openForm(kind, row = null, remove = false) {
            referenceRequest?.abort();
            references.value = [];
            formError.value = "";
            const referencePath = remove || kind === "category"
                ? null
                : kind === "item" ? "categories" : "expense-items";
            loadingReferences.value = referencePath !== null;

            const values = {
                name: row?.name ?? "",
                monthlyBudget: row?.monthlyBudget ?? "",
                isActive: row?.isActive ?? true,
                categoryId: row?.categoryId ?? "",
                date: row?.date ?? (filter.value === "day" && page.value === "transactions" ? day.value || today : today),
                amount: row?.amount ?? "",
                comment: row?.comment ?? "",
                expenseItemId: row?.expenseItemId ?? ""
            };

            form.value = { kind, row, remove, values };
            await nextTick();
            dialog.value.showModal();

            if (referencePath) {
                const controller = new AbortController();
                referenceRequest = controller;
                try {
                    references.value = await api(referencePath, { signal: controller.signal });
                } catch (error) {
                    if (!controller.signal.aborted) {
                        formError.value = error.message;
                    }
                } finally {
                    if (referenceRequest === controller) {
                        loadingReferences.value = false;
                    }
                }
            }
        }

        function closeForm() {
            referenceRequest?.abort();
            referenceRequest = undefined;
            dialog.value.close();
            form.value = null;
        }

        function closeUnlessSaving() {
            if (!saving.value) {
                closeForm();
            }
        }

        function goToFromForm(key) {
            closeForm();
            window.location.hash = key;
        }

        async function saveForm() {
            if (cannotSave.value) {
                return;
            }

            const { kind, row, remove, values } = form.value;
            const path = resources[kind].path + (row ? "/" + row.id : "");
            let data;
            if (!remove) {
                if (kind === "category") {
                    data = { name: values.name, monthlyBudget: Number(values.monthlyBudget), isActive: values.isActive };
                } else if (kind === "item") {
                    data = { name: values.name, categoryId: values.categoryId, isActive: values.isActive };
                } else {
                    data = {
                        date: values.date,
                        amount: Number(values.amount),
                        comment: values.comment,
                        expenseItemId: articleLocked.value ? originalArticle.value.id : values.expenseItemId
                    };
                }
            }

            saving.value = true;
            formError.value = "";
            try {
                await api(path, { method: remove ? "DELETE" : row ? "PUT" : "POST", data });
                closeForm();
                await reload();
            } catch (error) {
                formError.value = error.message;
            } finally {
                saving.value = false;
            }
        }

        return {
            navigation, page, pageTitle, day, month, filter, budgets, categories, items, entries, recent,
            daily, badgeLabels, budgetColors, totals, loading, loadError, reload, viewDailyTransactions, progress,
            dialog, form, dialogTitle, saving, formError, references, loadingReferences, availableArticles,
            articleLocked, openForm, closeUnlessSaving, goToFromForm, saveForm, cannotSave, displayDate, cash
        };
    }
}).mount("#app");
