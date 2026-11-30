#if !WM_IDLE
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Xml;
using Appearance;
using Motion;
using Newtonsoft.Json;
using NUnit.Framework;
using Rigging;
using SceneContent;
using SceneSequence;
using UnityEngine;
using Wardrobe;
using WitchMendokusai.DomainSDK.Alchemy;
using WitchMendokusai.DomainSDK.Aspect;
using WitchMendokusai.DomainSDK.Homestead;

namespace WitchMendokusai.Tests
{
	// IL2CPP High 가지치기에서 Json.NET 반사 직렬화 및 역직렬화 대상 DTO 보존 검증
	public sealed class LinkXmlJsonPreservationTests
	{
		private const string LINK_XML_RELATIVE_PATH = "_WitchMendokusai/Core/link.xml";
		private static readonly string[] OWNED_NAMESPACE_PREFIXES = new string[]
		{
			"WitchMendokusai",
			"Appearance",
			"Motion",
			"Rigging",
			"SceneContent",
			"SceneSequence",
			"Wardrobe",
		};

		[Test]
		public void Json_reflection_roots_are_preserved_in_link_xml()
		{
			string xmlContent = File.ReadAllText(GetLinkXmlPath());
			List<string> unpreserved = FindUnpreservedJsonTypes(xmlContent, BuildJsonReflectionRoots());
			Assert.That(unpreserved, Is.Empty, "Core/link.xml 누락 DTO:\n" + string.Join("\n", unpreserved));
		}

		[Test]
		public void Link_xml_entries_resolve_to_real_assemblies_and_types()
		{
			XmlDocument document = new XmlDocument();
			document.Load(GetLinkXmlPath());
			List<string> problems = new List<string>();

			XmlNodeList assemblyNodes = document.SelectNodes("/linker/assembly");
			Assert.That(assemblyNodes, Is.Not.Null);

			for (int i = 0; i < assemblyNodes.Count; i++)
			{
				XmlNode assemblyNode = assemblyNodes[i];
				string assemblyName = GetAttributeValue(assemblyNode, "fullname");
				if (string.IsNullOrEmpty(assemblyName))
				{
					problems.Add("<assembly fullname 비어 있음>");
					continue;
				}
				if (string.Equals(GetAttributeValue(assemblyNode, "ignoreIfMissing"), "1", StringComparison.Ordinal) == false)
				{
					problems.Add("ignoreIfMissing=\"1\" 누락: " + assemblyName);
				}

				Assembly loadedAssembly = TryLoadAssemblyByName(assemblyName);
				if (loadedAssembly == null)
				{
					problems.Add("어셈블리 없음: " + assemblyName);
					continue;
				}

				string assemblyPreserve = GetAttributeValue(assemblyNode, "preserve");
				XmlNodeList typeNodes = assemblyNode.SelectNodes("type");
				bool hasChildTypes = typeNodes != null && typeNodes.Count > 0;
				if (hasChildTypes == false && string.Equals(assemblyPreserve, "all", StringComparison.Ordinal) == false)
				{
					problems.Add("하위 type 없는 assembly 의 preserve=\"all\" 누락: " + assemblyName);
					continue;
				}
				if (hasChildTypes == false)
				{
					continue;
				}

				for (int j = 0; j < typeNodes.Count; j++)
				{
					XmlNode typeNode = typeNodes[j];
					string typeName = GetAttributeValue(typeNode, "fullname");
					string typePreserve = GetAttributeValue(typeNode, "preserve");
					if (string.IsNullOrEmpty(typeName) || loadedAssembly.GetType(typeName) == null)
					{
						problems.Add(assemblyName + " :: " + typeName);
						continue;
					}
					if (string.Equals(assemblyPreserve, "all", StringComparison.Ordinal) == false
						&& string.Equals(typePreserve, "all", StringComparison.Ordinal) == false)
					{
						problems.Add("preserve=\"all\" 누락: " + assemblyName + " :: " + typeName);
					}
				}
			}

			Assert.That(problems, Is.Empty, "Core/link.xml 잘못된 항목:\n" + string.Join("\n", problems));
		}

		[Test]
		public void Missing_homestead_entry_is_detected()
		{
			const string MINIMAL_XML = "<linker><assembly fullname=\"WM.Core\" preserve=\"all\" ignoreIfMissing=\"1\" /></linker>";
			List<string> unpreserved = FindUnpreservedJsonTypes(MINIMAL_XML, new Type[] { typeof(HomesteadCatalog) });
			Assert.That(unpreserved, Does.Contain("WitchMendokusai.DomainSDK.Homestead :: WitchMendokusai.DomainSDK.Homestead.HoneyDef"));
		}

		private static string GetLinkXmlPath() => Path.Combine(Application.dataPath, LINK_XML_RELATIVE_PATH);

		private static List<Type> BuildJsonReflectionRoots()
		{
			List<Type> roots = new List<Type>
			{
				typeof(HomesteadCatalog),
				typeof(HomesteadState),
				typeof(GameData),
				typeof(InventorySlotSaveData),
				typeof(SkillTreeFile),
				typeof(AspectPuzzleBook),
				typeof(UGCRecipeManifest),
				typeof(UGCTriggerEventData),
				typeof(UGCMapManifestData),
				typeof(UGCSeedManifestData),
				typeof(AppearanceDocument),
				typeof(PoseClip),
				typeof(RigDefinition),
				typeof(SceneDocument),
				typeof(SequenceDocument),
				typeof(WardrobeDocument),
			};

			List<IFeatureSaveSlice> slices = FeatureRegistry.CreateSaveSlices();
			for (int i = 0; i < slices.Count; i++)
			{
				Type sliceType = slices[i].GetType();
				// HomesteadSaveSlice 는 자신이 아니라 내부 HomesteadState 만 JsonConvert 에 전달
				if (sliceType == typeof(HomesteadSaveSlice))
				{
					continue;
				}
				roots.Add(sliceType);
			}

			return roots;
		}

		private static List<string> FindUnpreservedJsonTypes(string xmlContent, IReadOnlyList<Type> roots)
		{
			XmlDocument document = new XmlDocument();
			document.LoadXml(xmlContent);

			HashSet<string> preservedAssemblies = new HashSet<string>(StringComparer.Ordinal);
			HashSet<string> preservedTypes = new HashSet<string>(StringComparer.Ordinal);

			XmlNodeList assemblyNodes = document.SelectNodes("/linker/assembly");
			if (assemblyNodes != null)
			{
				for (int i = 0; i < assemblyNodes.Count; i++)
				{
					XmlNode assemblyNode = assemblyNodes[i];
					string assemblyName = GetAttributeValue(assemblyNode, "fullname");
					string assemblyPreserve = GetAttributeValue(assemblyNode, "preserve");
					if (string.IsNullOrEmpty(assemblyName))
					{
						continue;
					}
					if (string.Equals(assemblyPreserve, "all", StringComparison.Ordinal))
					{
						preservedAssemblies.Add(assemblyName);
					}

					XmlNodeList typeNodes = assemblyNode.SelectNodes("type");
					if (typeNodes == null)
					{
						continue;
					}
					for (int j = 0; j < typeNodes.Count; j++)
					{
						XmlNode typeNode = typeNodes[j];
						string typeName = GetAttributeValue(typeNode, "fullname");
						string typePreserve = GetAttributeValue(typeNode, "preserve");
						if (string.IsNullOrEmpty(typeName) == false && string.Equals(typePreserve, "all", StringComparison.Ordinal))
						{
							preservedTypes.Add(assemblyName + " :: " + typeName);
						}
					}
				}
			}

			HashSet<Type> visited = new HashSet<Type>();
			Queue<Type> pending = new Queue<Type>();
			for (int i = 0; i < roots.Count; i++)
			{
				EnqueueReachableType(roots[i], pending);
			}

			List<string> unpreserved = new List<string>();
			const BindingFlags INSTANCE_MEMBERS = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
			while (pending.Count > 0)
			{
				Type currentType = pending.Dequeue();
				if (visited.Add(currentType) == false)
				{
					continue;
				}
				if (currentType.IsEnum || currentType.IsPrimitive)
				{
					continue;
				}

				if (currentType.IsInterface || currentType.IsAbstract || currentType.IsSealed == false)
				{
					EnqueueDerivedOwnedTypes(currentType, pending);
				}

				if (currentType.IsInterface == false && currentType.IsAbstract == false)
				{
					string assemblyName = currentType.Assembly.GetName().Name;
					string key = assemblyName + " :: " + currentType.FullName;
					if (preservedAssemblies.Contains(assemblyName) == false && preservedTypes.Contains(key) == false)
					{
						unpreserved.Add(key);
					}
				}

				ConstructorInfo[] constructors = currentType.GetConstructors(INSTANCE_MEMBERS);
				for (int i = 0; i < constructors.Length; i++)
				{
					ConstructorInfo constructor = constructors[i];
					if (constructor.IsDefined(typeof(JsonConstructorAttribute), inherit: false) == false)
					{
						continue;
					}
					ParameterInfo[] parameters = constructor.GetParameters();
					for (int j = 0; j < parameters.Length; j++)
					{
						EnqueueReachableType(parameters[j].ParameterType, pending);
					}
				}

				PropertyInfo[] properties = currentType.GetProperties(INSTANCE_MEMBERS);
				for (int i = 0; i < properties.Length; i++)
				{
					PropertyInfo property = properties[i];
					if (property.GetIndexParameters().Length > 0 || property.IsDefined(typeof(JsonIgnoreAttribute), inherit: true))
					{
						continue;
					}
					bool isPublicProperty = (property.GetMethod != null && property.GetMethod.IsPublic)
						|| (property.SetMethod != null && property.SetMethod.IsPublic);
					if (isPublicProperty == false && property.IsDefined(typeof(JsonPropertyAttribute), inherit: true) == false)
					{
						continue;
					}
					EnqueueReachableType(property.PropertyType, pending);
				}

				FieldInfo[] fields = currentType.GetFields(INSTANCE_MEMBERS);
				for (int i = 0; i < fields.Length; i++)
				{
					FieldInfo field = fields[i];
					if (field.IsDefined(typeof(JsonIgnoreAttribute), inherit: true) || field.IsDefined(typeof(NonSerializedAttribute), inherit: true))
					{
						continue;
					}
					if (field.IsPublic == false && field.IsDefined(typeof(JsonPropertyAttribute), inherit: true) == false)
					{
						continue;
					}
					EnqueueReachableType(field.FieldType, pending);
				}
			}

			return unpreserved;
		}

		private static void EnqueueDerivedOwnedTypes(Type baseType, Queue<Type> pending)
		{
			Assembly baseAssembly = baseType.Assembly;
			Type[] candidates = baseAssembly.GetTypes();
			for (int i = 0; i < candidates.Length; i++)
			{
				Type candidate = candidates[i];
				if (candidate != baseType && candidate.IsAbstract == false && baseType.IsAssignableFrom(candidate))
				{
					EnqueueReachableType(candidate, pending);
				}
			}
		}

		private static void EnqueueReachableType(Type targetType, Queue<Type> pending)
		{
			if (targetType == null)
			{
				return;
			}
			if (targetType.IsArray)
			{
				EnqueueReachableType(targetType.GetElementType(), pending);
				return;
			}
			if (targetType.IsGenericType)
			{
				Type[] genericArguments = targetType.GetGenericArguments();
				for (int i = 0; i < genericArguments.Length; i++)
				{
					EnqueueReachableType(genericArguments[i], pending);
				}
				return;
			}

			if (IsOwnedNamespace(targetType.Namespace))
			{
				pending.Enqueue(targetType);
			}
		}

		private static bool IsOwnedNamespace(string typeNamespace)
		{
			if (string.IsNullOrEmpty(typeNamespace))
			{
				return false;
			}
			for (int i = 0; i < OWNED_NAMESPACE_PREFIXES.Length; i++)
			{
				string prefix = OWNED_NAMESPACE_PREFIXES[i];
				if (string.Equals(typeNamespace, prefix, StringComparison.Ordinal)
					|| typeNamespace.StartsWith(prefix + ".", StringComparison.Ordinal))
				{
					return true;
				}
			}
			return false;
		}

		private static Assembly TryLoadAssemblyByName(string assemblyName)
		{
			try
			{
				return Assembly.Load(assemblyName);
			}
			catch (Exception)
			{
				return null;
			}
		}

		private static string GetAttributeValue(XmlNode node, string attributeName)
		{
			if (node?.Attributes == null)
			{
				return string.Empty;
			}
			XmlNode attribute = node.Attributes.GetNamedItem(attributeName);
			return attribute != null ? attribute.Value : string.Empty;
		}
	}
}
#endif
