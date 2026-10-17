// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1070:068a; signature and types are provisional.
// Calls: [FUN_1070_2a26, KERNEL::LOCALUNLOCK, KERNEL::LOCALLOCK, FUN_1068_0b7c]
// Callers: [FUN_1068_07c2]

int * __stdcall16far FUN_1070_068a(uint param_1,undefined2 param_2,uint param_3,int *param_4)

{
  uint *puVar1;
  undefined2 uVar2;
  char cVar3;
  undefined1 *puVar4;
  int iVar5;
  int *piVar6;
  
  piVar6 = param_4;
  puVar4 = (undefined1 *)LOCALLOCK();
  if ((param_1 & 8) != 0) {
    param_3 = 5;
  }
  if ((param_1 & 1) != 0) {
    param_3 = 1;
  }
  if ((param_3 == 0) && ((param_1 & 0x40) == 0)) goto LAB_1070_06d1;
  for (; ((param_1 & 2) != 0 && (param_3 == 5)); param_3 = param_3 & 0xff) {
LAB_1070_06d1:
    param_3 = FUN_1070_2a26(param_1,10,0x290,0x2cf0,param_2);
  }
  *puVar4 = 0xe;
  puVar4[1] = (undefined1)param_3;
  iVar5 = param_3 * 8;
  *(uint *)(puVar4 + 8) = *(uint *)(puVar4 + 8) & 0xffbf | 0x80;
  uVar2 = *(undefined2 *)(iVar5 + 0x7a0);
  *(undefined2 *)(puVar4 + 2) = *(undefined2 *)(iVar5 + 0x79e);
  *(undefined2 *)(puVar4 + 4) = uVar2;
  if (param_3 == 0) {
    puVar4[9] = puVar4[9] | 1;
  }
  LOCALUNLOCK(0x1070,param_4,piVar6);
  if (*(int *)(iVar5 + 0x79a) != 0) {
    iVar5 = FUN_1068_0b7c(0,0,0,*(undefined2 *)(iVar5 + 0x79c),*(int *)(iVar5 + 0x79a),3,param_4);
    if (iVar5 == 0) {
      param_4 = (int *)0x0;
    }
    else if (param_3 == 1) {
      *(byte *)(*param_4 + 9) = *(byte *)(*param_4 + 9) & 0xf9;
    }
    else {
      if (param_3 == 5) {
        cVar3 = '\x02';
      }
      else {
        cVar3 = '\x01';
      }
      puVar1 = (uint *)(*param_4 + 8);
      *puVar1 = *puVar1 ^ ((byte)(cVar3 << 1 ^ *(byte *)(*param_4 + 9)) & 6) << 8;
    }
  }
  return param_4;
}


