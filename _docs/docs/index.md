# Архитектура решения Ans.Net10

Решение разделено на 4 независимых NuGet-модуля:

```mermaid
graph TD
    Common[Ans.Net10.Common] --> Images[Ans.Net10.Images]
    Common --> Psql[Ans.Net10.Psql]
    Common --> Web[Ans.Net10.Web]
```
