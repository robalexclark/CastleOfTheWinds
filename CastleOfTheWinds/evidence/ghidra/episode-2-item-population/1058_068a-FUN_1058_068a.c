// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1058:068a; signature and types are provisional.
// Calls: [KERNEL::LOCALLOCK, KERNEL::LOCALUNLOCK, FUN_1050_0b7a, FUN_1058_29f8]
// Callers: [FUN_1050_07c0]

int * __stdcall16far FUN_1058_068a(uint param_1,undefined2 param_2,uint param_3,int *param_4)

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
  if ((param_3 == 0) && ((param_1 & 0x40) == 0)) goto LAB_1058_06d1;
  for (; ((param_1 & 2) != 0 && (param_3 == 5)); param_3 = param_3 & 0xff) {
LAB_1058_06d1:
    param_3 = FUN_1058_29f8(param_1,10,0x290,0x32f0,param_2);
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
  LOCALUNLOCK(0x1058,param_4,piVar6);
  if (*(int *)(iVar5 + 0x79a) != 0) {
    iVar5 = FUN_1050_0b7a(0,0,0,*(undefined2 *)(iVar5 + 0x79c),*(int *)(iVar5 + 0x79a),3,param_4);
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


