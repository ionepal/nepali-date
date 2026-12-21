# ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
# The picker uses no reflection, so apps that shrink their code need no extra rules.
# NepaliDate is Serializable; keep its serialization members for apps that serialize dates.
-keepclassmembers class com.ionepal.nepalidate.** implements java.io.Serializable {
    private static final long serialVersionUID;
    private java.lang.Object readResolve();
}
