using System.Diagnostics.CodeAnalysis;

namespace Mapster
{
    public static class TypeAdaptersUsedFrozenSnapshot
    {
        /// <summary>
        /// Adapt the source object to the destination type.
        /// </summary>
        /// <typeparam name="TDestination">Destination type.</typeparam>
        /// <param name="source">Source object to adapt.</param>
        /// <param name="snapshot">Configuration snapshot</param>
        /// <returns>Adapted destination type.</returns>
        [return: NotNullIfNotNull(nameof(source))]
        public static TDestination? Adapt<TDestination>(this object? source, FrozenTypeAdapterConfigSnapshot snapshot)
        {
            if (source == null)
                return snapshot.GetDynamicMapFunction<TDestination>(typeof(object))(source!)!;

           return FrozenDynamicHelper<TDestination>.Map(source)!;
        }

        /// <summary>
        /// Adapt the source object to the destination type.
        /// </summary>
        /// <typeparam name="TSource">Source type.</typeparam>
        /// <typeparam name="TDestination">Destination type.</typeparam>
        /// <param name="source">Source object to adapt.</param>
        /// <param name="snapshot">Configuration snapshot</param>
        /// <returns>Adapted destination type.</returns>
        public static TDestination Adapt<TSource, TDestination>(this TSource source, FrozenTypeAdapterConfigSnapshot snapshot)
        {
            return FrozenTypeAdapter<TSource, TDestination>.Map(source)!;
        }

        /// <summary>
        /// Adapt the source object to the existing destination object.
        /// </summary>
        /// <typeparam name="TSource">Source type.</typeparam>
        /// <typeparam name="TDestination">Destination type.</typeparam>
        /// <param name="source">Source object to adapt.</param>
        /// <param name="destination">The destination object to populate.</param>
        /// <param name="config">Configuration</param>
        /// <returns>Adapted destination type.</returns>
        public static TDestination Adapt<TSource, TDestination>(this TSource source, TDestination destination, FrozenTypeAdapterConfigSnapshot config)
        {
            return FrozenTypeAdapter<TSource,TDestination>.MapToTarget(source,destination);
        }

    }
}
