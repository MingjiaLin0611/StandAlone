using System.Collections;
using System.Collections.Generic;
using System;
using System.IO;
using UnityEngine;
using System.Text;

// Reference URL:
//	  http://blog.goo.ne.jp/torisu_tetosuki/e/209ad341d3ece2b1b4df24abf619d6e4
//	  http://mikudan.blog120.fc2.com/blog-entry-280.html

namespace Nightfall.Editor.Mmd
{
	namespace PMX
	{
		// PMXフォーマットクラス
		public class PMXFormat
		{
			public MetaHeader meta_header;
			public Header header;
			public VertexList vertex_list;
			public FaceVertexList face_vertex_list;
			public TextureList texture_list;
			public MaterialList material_list;
			public BoneList bone_list;
			public class MetaHeader
			{
				public string path;			// フルパス
				public string name;			// 拡張子とパス抜きのファイルの名前
				public string folder;		// ファイル名抜きのパス
			}

			public class Header
			{
				public enum StringCode {
					Utf16le,
					Utf8,
				}
				public enum IndexSize {
					Byte1 = 1,
					Byte2 = 2,
					Byte4 = 4,
				}
				public byte[] magic; // "PMX "
				public float version; // 00 00 80 3F == 1.00

				public byte dataSize;
				public StringCode encodeMethod;
				public byte additionalUV;
				public IndexSize vertexIndexSize;
				public IndexSize textureIndexSize;
				public IndexSize materialIndexSize;
				public IndexSize boneIndexSize;
				public IndexSize morphIndexSize;
				public IndexSize rigidbodyIndexSize;
				
				public string model_name;
				public string model_english_name;
				public string comment;
				public string english_comment;
			}

			public class VertexList
			{
				public Vertex[] vertex;  // 頂点データ(38bytes/頂点)
			}

			public class Vertex
			{
				public enum WeightMethod {
					BDEF1,
					BDEF2,
					BDEF4,
					SDEF,
					QDEF,
				}
				public Vector3 pos; // x, y, z // 座標
				public Vector3 normal_vec; // nx, ny, nz // 法線ベクトル
				public Vector2 uv; // u, v // UV座標 // MMDは頂点UV
				public Vector4[] add_uv; // x,y,z,w
				public BoneWeight bone_weight;
				public float edge_magnification;
				
			}
			
			public interface BoneWeight
			{
				Vertex.WeightMethod method {get;}
				uint bone1_ref {get;}
				uint bone2_ref {get;}
				uint bone3_ref {get;}
				uint bone4_ref {get;}
				float bone1_weight {get;}
				float bone2_weight {get;}
				float bone3_weight {get;}
				float bone4_weight {get;}
				Vector3 c_value {get;}
				Vector3 r0_value {get;}
				Vector3 r1_value {get;}
			}

			public class BDEF1 : BoneWeight
			{
				public Vertex.WeightMethod method {get{return Vertex.WeightMethod.BDEF1;}}
				public uint bone1_ref {get; set;}
				public uint bone2_ref {get{return 0;}}
				public uint bone3_ref {get{return 0;}}
				public uint bone4_ref {get{return 0;}}
				public float bone1_weight {get{return 1.0f;}}
				public float bone2_weight {get{return 0.0f;}}
				public float bone3_weight {get{return 0.0f;}}
				public float bone4_weight {get{return 0.0f;}}
				public Vector3 c_value {get{return Vector3.zero;}}
				public Vector3 r0_value {get{return Vector3.zero;}}
				public Vector3 r1_value {get{return Vector3.zero;}}
			}
			public class BDEF2 : BoneWeight
			{
				public Vertex.WeightMethod method {get{return Vertex.WeightMethod.BDEF2;}}
				public uint bone1_ref {get; set;}
				public uint bone2_ref {get; set;}
				public float bone1_weight {get; set;}
				public uint bone3_ref {get{return 0;}}
				public uint bone4_ref {get{return 0;}}
				public float bone2_weight {get{return 1.0f - bone1_weight;}}
				public float bone3_weight {get{return 0.0f;}}
				public float bone4_weight {get{return 0.0f;}}
				public Vector3 c_value {get{return Vector3.zero;}}
				public Vector3 r0_value {get{return Vector3.zero;}}
				public Vector3 r1_value {get{return Vector3.zero;}}
			}
			public class BDEF4 : BoneWeight
			{
				public Vertex.WeightMethod method {get{return Vertex.WeightMethod.BDEF4;}}
				public uint bone1_ref {get; set;}
				public uint bone2_ref {get; set;}
				public uint bone3_ref {get; set;}
				public uint bone4_ref {get; set;}
				public float bone1_weight {get; set;}
				public float bone2_weight {get; set;}
				public float bone3_weight {get; set;}
				public float bone4_weight {get; set;}
				public Vector3 c_value {get{return Vector3.zero;}}
				public Vector3 r0_value {get{return Vector3.zero;}}
				public Vector3 r1_value {get{return Vector3.zero;}}
			}
			public class SDEF : BoneWeight
			{
				public Vertex.WeightMethod method {get{return Vertex.WeightMethod.SDEF;}}
				public uint bone1_ref {get; set;}
				public uint bone2_ref {get; set;}
				public float bone1_weight {get; set;}
				public Vector3 c_value {get; set;}
				public Vector3 r0_value {get; set;}
				public Vector3 r1_value {get; set;}
				public uint bone3_ref {get{return 0;}}
				public uint bone4_ref {get{return 0;}}
				public float bone2_weight {get{return 1.0f - bone1_weight;}}
				public float bone3_weight {get{return 0.0f;}}
				public float bone4_weight {get{return 0.0f;}}
			}
			public class QDEF : BoneWeight
			{
				public Vertex.WeightMethod method {get{return Vertex.WeightMethod.QDEF;}}
				public uint bone1_ref {get; set;}
				public uint bone2_ref {get; set;}
				public uint bone3_ref {get; set;}
				public uint bone4_ref {get; set;}
				public float bone1_weight {get; set;}
				public float bone2_weight {get; set;}
				public float bone3_weight {get; set;}
				public float bone4_weight {get; set;}
				public Vector3 c_value {get{return Vector3.zero;}}
				public Vector3 r0_value {get{return Vector3.zero;}}
				public Vector3 r1_value {get{return Vector3.zero;}}
			}

			// 面頂点リスト
			public class FaceVertexList
			{
				public uint[] face_vert_index; // 頂点番号(3個/面)
			}

			public class TextureList
			{
				public string[] texture_file;	// 100byte * 10個固定 
			}
			
			public class MaterialList
			{
				public Material[] material; // 材質データ(70bytes/material)
			}

			public class Material
			{
				[Flags]
				public enum Flag {
					Reversible			= 1<< 0, //両面描画
					CastShadow			= 1<< 1, //地面影
					CastSelfShadow		= 1<< 2, //セルフシャドウマップへの描画
					ReceiveSelfShadow	= 1<< 3, //セルフシャドウの描画
					Edge				= 1<< 4, //エッジ描画
				}
				public enum SphereMode {
					Null,		//無し
					MulSphere,	//乗算スフィア
					AddSphere,	//加算スフィア
					SubTexture,	//サブテクスチャ
				}
				public string name;
				public string english_name;

				public Color diffuse_color; // dr, dg, db, da // 減衰色
				public Color specular_color; // sr, sg, sb // 光沢色
				public float specularity;
				public Color ambient_color; // mr, mg, mb // 環境色(ambient)
				public Flag flag;
				public Color edge_color; // r, g, b, a
				public float edge_size;
				public uint usually_texture_index;
				public uint sphere_texture_index;
				public SphereMode sphere_mode;
				public byte common_toon;
				public uint toon_texture_index;
				public string memo;
				public uint face_vert_count; // 面頂点数 // インデックスに変換する場合は、材質0から順に加算
			}

			public class BoneList
			{
				public Bone[] bone; // ボーンデータ(39bytes/bone)
			}

			public class Bone
			{
				[Flags]
				public enum Flag {
					Connection				= 1<< 0, //接続先(PMD子ボーン指定)表示方法(ON:ボーンで指定、OFF:座標オフセットで指定)
					Rotatable				= 1<< 1, //回転可能
					Movable					= 1<< 2, //移動可能
					DisplayFlag				= 1<< 3, //表示
					CanOperate				= 1<< 4, //操作可
					IkFlag					= 1<< 5, //IK
					AddLocal				= 1<< 7, //ローカル付与 | 付与対象(ON:親のローカル変形量、OFF:ユーザー変形値／IKリンク／多重付与)
					AddRotation				= 1<< 8, //回転付与
					AddMove					= 1<< 9, //移動付与
					FixedAxis				= 1<<10, //軸固定
					LocalAxis				= 1<<11, //ローカル軸
					PhysicsTransform		= 1<<12, //物理後変形
					ExternalParentTransform	= 1<<13, //外部親変形
				}
				public string bone_name; // ボーン名
				public string bone_english_name;
				public Vector3 bone_position;
				public uint parent_bone_index; // 親ボーン番号(ない場合はuint.MaxValue)
				public int transform_level;
				public Flag bone_flag;
				public Vector3 position_offset;
				public uint connection_index;
				public uint additional_parent_index;
				public float additional_rate;
				public Vector3 axis_vector;
				public Vector3 x_axis_vector;
				public Vector3 z_axis_vector;
				public uint key_value;
				public IK_Data ik_data;
			}

			public class IK_Data
			{
				public uint ik_bone_index; // IKボーン番号
				public uint iterations; // 再帰演算回数 // IK値1
				public float limit_angle;
				public IK_Link[] ik_link;
			}
			
			public class IK_Link
			{
				public uint target_bone_index;
				public byte angle_limit;
				public Vector3 lower_limit;
				public Vector3 upper_limit;
			}
			
		}
	}
	namespace PMD
	{
		// PMDのフォーマットクラス
		public class PMDFormat
		{
			public string path;			// フルパス
			public string name;			// 拡張子とパス抜きのファイルの名前
			public string folder;		// ファイル名抜きのパス
			
			public Header head;
			public VertexList vertex_list;
			public FaceVertexList face_vertex_list;
			public MaterialList material_list;
			public BoneList bone_list;
			public class Header
			{
				public byte[] magic; // "Pmd"
				public float version; // 00 00 80 3F == 1.00
				public string model_name;
				public string comment;
			}

			public class VertexList
			{
				public uint vert_count; // 頂点数
				public Vertex[] vertex;  // 頂点データ(38bytes/頂点)
			}

			public class Vertex
			{
				public Vector3 pos; // x, y, z // 座標
				public Vector3 normal_vec; // nx, ny, nz // 法線ベクトル
				public Vector2 uv; // u, v // UV座標 // MMDは頂点UV
				public ushort[] bone_num; // ボーン番号1、番号2 // モデル変形(頂点移動)時に影響
				public byte bone_weight; // ボーン1に与える影響度 // min:0 max:100 // ボーン2への影響度は、(100 - bone_weight)
				public byte edge_flag; // 0:通常、1:エッジ無効 // エッジ(輪郭)が有効の場合
			}

			// 面頂点リスト
			public class FaceVertexList
			{
				public uint face_vert_count; // 頂点数
				public ushort[] face_vert_index; // 頂点番号(3個/面)
			}

			public class MaterialList
			{
				public uint material_count; // 材質数
				public Material[] material; // 材質データ(70bytes/material)
			}

			public class Material
			{
				public Color diffuse_color; // dr, dg, db // 減衰色
				public float alpha;
				public float specularity;
				public Color specular_color; // sr, sg, sb // 光沢色
				public Color mirror_color; // mr, mg, mb // 環境色(ambient)
				public byte toon_index; // toon??.bmp // 0.bmp:0xFF, 1(01).bmp:0x00 ・・・ 10.bmp:0x09
				public byte edge_flag; // 輪郭、影
				public uint face_vert_count; // 面頂点数 // インデックスに変換する場合は、材質0から順に加算
				public string texture_file_name; // テクスチャファイル名またはスフィアファイル名 // 20バイトぎりぎりまで使える(終端の0x00は無くても動く)
				public string sphere_map_name;	// スフィアマップ用
				
				/*
				テクスチャファイル名またはスフィアファイル名の補足：

				テクスチャファイルにスフィアファイルを乗算または加算する場合
				(MMD 5.12以降)
				"テクスチャ名.bmp*スフィア名.sph" で乗算
				"テクスチャ名.bmp*スフィア名.spa" で加算

				(MMD 5.11)
				"テクスチャ名.bmp/スフィア名.sph" で乗算

				(MMD 5.09あたり-)
				"テクスチャ名.bmp" または "スフィア名.sph"
				*/
			}

			public class BoneList
			{
				public ushort bone_count; // ボーン数
				public Bone[] bone; // ボーンデータ(39bytes/bone)
			}

			public class Bone
			{
				public string bone_name; // ボーン名
				public ushort parent_bone_index; // 親ボーン番号(ない場合は0xFFFF)
				public ushort tail_pos_bone_index; // tail位置のボーン番号(チェーン末端の場合は0xFFFF) // 親：子は1：多なので、主に位置決め用
				public byte bone_type; // ボーンの種類
				public ushort ik_parent_bone_index; // IKボーン番号(影響IKボーン。ない場合は0)
				public Vector3 bone_head_pos; // x, y, z // ボーンのヘッドの位置

				/*
				・ボーンの種類
				0:回転 1:回転と移動 2:IK 3:不明 4:IK影響下 5:回転影響下 6:IK接続先 7:非表示 8:捻り 9:回転運動
				*/
			}

		}
	}
}
